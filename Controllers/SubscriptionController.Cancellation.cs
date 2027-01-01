using System.Globalization;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

public partial class SubscriptionController
{
    [HttpGet("{id}/provider-cancellation/coworkers")]
    public async Task<IActionResult> GetCancellationCoworkers(int id, [FromQuery] int providerUserId)
    {
        var subscription = await ProviderSubscriptions(id, providerUserId).FirstOrDefaultAsync();
        if (subscription == null)
        {
            return NotFound(new { message = "Subscription not found for this provider." });
        }

        return Ok(await CancellationCoworkers(subscription.ProviderId, subscription.ServiceId, providerUserId)
            .OrderBy(coworker => coworker.ProviderName)
            .ToListAsync());
    }

    [HttpPost("{id}/provider-cancellation")]
    public async Task<IActionResult> ScheduleProviderCancellation(int id, [FromBody] ProviderCancellationInput input)
    {
        var subscription = await ProviderSubscriptions(id, input.ProviderUserId).FirstOrDefaultAsync();
        if (subscription == null)
        {
            return NotFound(new { message = "Subscription not found for this provider." });
        }

        if (subscription.CancellationEffectiveAt != null)
        {
            return Ok(new { message = "Cancellation is already scheduled." });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        if (input.ReplacementProviderId is int replacementId
            && !await CancellationCoworkers(subscription.ProviderId, subscription.ServiceId, input.ProviderUserId)
                .AnyAsync(coworker => coworker.ProviderId == replacementId))
        {
            return BadRequest(new { message = "Select an active coworker who offers this service." });
        }

        var effectiveAt = _context.Clock.Now.AddDays(3);
        int scheduled = await _context.Subscriptions
            .Where(s => s.SubscriptionId == id && s.Status == "ACTIVE" && s.CancellationEffectiveAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(s => s.CancellationEffectiveAt, effectiveAt)
                .SetProperty(s => s.CancellationReplacementProviderId, input.ReplacementProviderId));
        if (scheduled == 0)
        {
            return Conflict(new { message = "The subscription has changed. Refresh to see its current status." });
        }

        string serviceName = await GetServiceName(subscription.ServiceId) ?? "Service";
        string providerName = (await GetResidentContact(input.ProviderUserId))?.UserName ?? "Your service provider";
        string endTime = effectiveAt.ToString("dd MMM yyyy 'at' h:mm tt", CultureInfo.InvariantCulture);
        await _notifController.InsertNotification(
            subscription.ResidentId,
            "Subscription cancellation notice",
            $"{providerName} will stop providing {serviceName} in three days, on {endTime} (Pakistan time).",
            "VISIT");
        await transaction.CommitAsync();

        return Ok(new { message = "Cancellation scheduled. The resident has been notified." });
    }

    internal async Task ProcessDueProviderCancellations(CancellationToken stoppingToken)
    {
        var due = _context.Subscriptions.Where(s => s.CancellationEffectiveAt <= _context.Clock.Now
            && (s.Status == "ACTIVE" || s.Status == "PAUSED"));
        var ids = await due.Select(s => s.SubscriptionId).ToListAsync(stoppingToken);
        foreach (int id in ids)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(stoppingToken);
            // Stop visits at the end of the notice and lock the row while checking settlement.
            var subscription = due.Where(s => s.SubscriptionId == id);
            bool serviceEnded = await subscription.Where(s => s.Status == "ACTIVE")
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, "PAUSED"), stoppingToken) > 0;
            if (!serviceEnded && await subscription.Where(s => s.Status == "PAUSED")
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, "PAUSED"), stoppingToken) == 0)
            {
                continue;
            }

            var unpaid = await _payController.GetUnpaidSummaryPayment(id);
            var current = await subscription.AsNoTracking().SingleAsync(stoppingToken);
            bool settled = unpaid is { UnpaidAmount: 0, PaymentRequestStatus: not ("REQUESTED" or "PAID_PENDING_CONFIRMATION") };
            if (settled)
            {
                await CancelSubscription(id);
                await NotifyCancellationCompleted(current);
            }
            else if (serviceEnded)
            {
                var provider = await _context.ServiceProviders.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.ProviderId == current.ProviderId, stoppingToken);
                if (provider != null)
                {
                    string serviceName = await GetServiceName(current.ServiceId) ?? "Service";
                    string residentName = (await GetResidentContact(current.ResidentId))?.UserName ?? "Resident";
                    await _notifController.InsertNotification(provider.UserId, "Subscription Service Ended",
                        $"The three-day notice for {serviceName} with {residentName} has ended. Visits have stopped. Complete the outstanding payment to close the subscription.", "VISIT");
                }
            }

            if (current.CancellationReplacementProviderId is int replacementId)
            {
                await SendReplacementRecommendation(current, replacementId, stoppingToken);
                if (!settled)
                {
                    await subscription.ExecuteUpdateAsync(update =>
                        update.SetProperty(s => s.CancellationReplacementProviderId, (int?)null), stoppingToken);
                }
            }

            await transaction.CommitAsync(stoppingToken);
        }
    }

    private IQueryable<Subscription> ProviderSubscriptions(int id, int providerUserId) =>
        _context.Subscriptions.AsNoTracking().Where(s => s.SubscriptionId == id
            && _context.ServiceProviders.Any(p => p.ProviderId == s.ProviderId && p.UserId == providerUserId));

    private IQueryable<CancellationCoworker> CancellationCoworkers(int providerId, int serviceId, int providerUserId) =>
        from provider in _context.BookableProviders
        join user in _context.Users on provider.UserId equals user.UserId
        where provider.ServiceId == serviceId && provider.ProviderId != providerId
            && user.Role == "PROVIDER"
            && _context.Alternates.Any(coworker => coworker.UserId == providerUserId
                && coworker.UserRole == "PROVIDER" && coworker.Status == "ACTIVE"
                && (coworker.AlternateType == "COLLEAGUE" || coworker.AlternateType == "BACKUP")
                && (coworker.LinkedUserId == user.UserId
                    || (coworker.LinkedUserId == null && coworker.Phone != "" && coworker.Phone == user.ContactNo
                        && coworker.Name == user.UserName)))
        select new CancellationCoworker { ProviderId = provider.ProviderId, ProviderName = user.UserName };

    private async Task SendReplacementRecommendation(Subscription subscription, int replacementId, CancellationToken stoppingToken)
    {
        var sender = await (from provider in _context.ServiceProviders
                            join user in _context.Users on provider.UserId equals user.UserId
                            where provider.ProviderId == subscription.ProviderId
                            select new { user.UserId, user.UserName }).FirstOrDefaultAsync(stoppingToken);
        if (sender == null) return;

        var replacement = await CancellationCoworkers(subscription.ProviderId, subscription.ServiceId, sender.UserId)
            .Where(coworker => coworker.ProviderId == replacementId)
            .FirstOrDefaultAsync(stoppingToken);
        if (replacement == null) return;

        string serviceName = await GetServiceName(subscription.ServiceId) ?? "Service";
        string message = $"{sender.UserName} will no longer provide your {serviceName} service. You can request service from {replacement.ProviderName} instead.";
        await SendReplacementRecommendations(sender.UserId, replacement.ProviderId, subscription.ServiceId,
            [subscription.ResidentId], message, null, stoppingToken);
    }

    private async Task SendReplacementRecommendations(int senderId, int providerId, int serviceId,
        IEnumerable<int> residentIds, string message, DateTime? serviceStartOn, CancellationToken stoppingToken)
    {
        var recommendations = residentIds.Select(residentId => new RecommendationEntry
        {
            SenderUserId = senderId,
            RecipientUserId = residentId,
            ProviderId = providerId,
            ServiceId = serviceId,
            ServiceStartOn = serviceStartOn,
            CreatedAt = _context.Clock.Now,
        }).ToList();
        _context.Recommendations.AddRange(recommendations);
        await _context.SaveChangesAsync(stoppingToken);

        _context.Notifications.AddRange(recommendations.Select(recommendation => new Notification
        {
            UserId = recommendation.RecipientUserId,
            Title = "Recommended Replacement Provider",
            Message = message,
            Type = "RECOMMENDATION",
            RecommendationId = recommendation.RecommendationId,
            CreatedAt = _context.Clock.Now,
        }));
        await _context.SaveChangesAsync(stoppingToken);
    }

    private async Task NotifyCancellationCompleted(Subscription subscription)
    {
        string serviceName = await GetServiceName(subscription.ServiceId) ?? "Service";
        string residentName = (await GetResidentContact(subscription.ResidentId))?.UserName ?? "Resident";
        int? providerUserId = await _context.ServiceProviders
            .Where(p => p.ProviderId == subscription.ProviderId)
            .Select(p => (int?)p.UserId)
            .FirstOrDefaultAsync();

        await _notifController.InsertNotification(subscription.ResidentId, "Subscription Cancelled",
            $"Your subscription for {serviceName} has been cancelled. All dues were settled.", "VISIT");

        if (providerUserId is > 0)
        {
            await _notifController.InsertNotification(providerUserId.Value, "Subscription Cancelled",
                $"The subscription for {serviceName} with resident {residentName} has been cancelled.", "VISIT");
        }
    }

    private sealed class CancellationCoworker
    {
        public int ProviderId { get; init; }
        public required string ProviderName { get; init; }
    }

    public sealed record ProviderCancellationInput(int ProviderUserId, int? ReplacementProviderId);
}
