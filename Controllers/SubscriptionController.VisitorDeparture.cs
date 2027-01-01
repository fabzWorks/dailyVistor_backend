using System.Globalization;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

public partial class SubscriptionController
{
    [HttpGet("provider-departure/{providerUserId:int}")]
    public async Task<IActionResult> GetVisitorDeparture(int providerUserId)
    {
        var visitor = await VisitorAccount(providerUserId).AsNoTracking().FirstOrDefaultAsync();
        if (visitor == null) return NotFound(new { message = "Visitor account not found." });

        bool noticeOpen = visitor.VisitorDepartureAt > _context.Clock.Now;
        ServiceProviderProfile? provider = await _context.ServiceProviders.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == providerUserId);
        bool canRecommend = noticeOpen && visitor.VisitorReplacementProviderId == null && provider != null
            && await OpenVisitorSubscriptions(provider.ProviderId).AnyAsync();
        return Ok(new
        {
            noticeEndsAt = visitor.VisitorDepartureAt,
            closedAt = visitor.VisitorClosedAt,
            recommendationSent = visitor.VisitorReplacementProviderId != null,
            noticeOpen,
            canRecommend,
            coworkers = canRecommend && provider != null
                ? await CancellationCoworkers(provider.ProviderId, provider.ServiceId, providerUserId)
                    .OrderBy(coworker => coworker.ProviderName).ToListAsync()
                : [],
        });
    }

    [HttpPost("provider-departure/{providerUserId:int}")]
    public async Task<IActionResult> ScheduleVisitorDeparture(int providerUserId, [FromBody] VisitorDepartureInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Password)) return BadRequest(new { message = "Enter your account password." });
        var account = VisitorAccount(providerUserId).Where(u => u.UserPassword == input.Password);
        var visitor = await account.AsNoTracking().FirstOrDefaultAsync();
        if (visitor == null) return Unauthorized(new { message = "Your account password is incorrect." });
        if (visitor.VisitorDepartureAt != null) return Ok(new { message = "Account removal is already scheduled." });

        await using var transaction = await _context.Database.BeginTransactionAsync();
        DateTime noticeEndsAt = _context.Clock.Now.AddDays(3);
        int scheduled = await account.Where(u => u.VisitorDepartureAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.VisitorDepartureAt, noticeEndsAt));
        if (scheduled == 0) return Conflict(new { message = "The account has changed. Refresh the profile to check its status." });

        var provider = await _context.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == providerUserId);
        if (provider != null)
        {
            await SimpleAdvertisementController.StopAsync(_context, provider.ProviderId);
            await _context.AdvertisementPackagePurchases.Where(purchase => purchase.ProviderId == provider.ProviderId && purchase.Active)
                .ExecuteUpdateAsync(update => update.SetProperty(purchase => purchase.Active, false));
            await _context.Notifications.Where(n => n.ProviderId == provider.ProviderId && n.Type == RatingAdvertisementController.NotificationType)
                .ExecuteDeleteAsync();
            string service = await GetServiceName(provider.ServiceId) ?? "service";
            string deadline = noticeEndsAt.ToString("dd MMM yyyy 'at' h:mm tt", CultureInfo.InvariantCulture);
            var subscriptions = OpenVisitorSubscriptions(provider.ProviderId);
            var residentIds = await subscriptions.Select(s => s.ResidentId).Distinct().ToListAsync();
            await subscriptions.Where(s => s.CancellationEffectiveAt == null || s.CancellationEffectiveAt > noticeEndsAt)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.CancellationEffectiveAt, noticeEndsAt));
            foreach (int residentId in residentIds)
            {
                AddDepartureNotification(residentId, "Visitor leaving permanently",
                    $"{visitor.UserName} is leaving the app permanently. Their {service} visits will end by {deadline} (Pakistan time).", "VISIT");
            }

            var pending = _context.ServiceRequests.Where(r => r.ProviderId == provider.ProviderId && r.Status == "PENDING");
            var waitingResidents = await pending.Select(r => r.ResidentId).Distinct().ToListAsync();
            await pending.ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, "REJECTED"));
            foreach (int residentId in waitingResidents)
            {
                AddDepartureNotification(residentId, "Service request closed",
                    $"Your pending request with {visitor.UserName} was closed because the visitor is leaving the app.", "REQUEST");
            }
        }

        AddDepartureNotification(providerUserId, "Account removal scheduled",
            "Your three-day notice has started. You can recommend a coworker to your residents from your profile before the notice ends. This is optional.", "VISIT");
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { message = "Account removal is scheduled after three days. Your residents have been notified." });
    }

    [HttpPost("provider-departure/{providerUserId:int}/recommendation")]
    public async Task<IActionResult> RecommendVisitorDepartureReplacement(int providerUserId, [FromBody] VisitorDepartureRecommendationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Password)) return BadRequest(new { message = "Enter your account password." });
        var account = VisitorAccount(providerUserId).Where(u => u.UserPassword == input.Password);
        var visitor = await account.AsNoTracking().FirstOrDefaultAsync();
        if (visitor == null) return Unauthorized(new { message = "Your account password is incorrect." });
        if (visitor.VisitorReplacementProviderId != null) return Ok(new { message = "Your recommendation has already been sent." });
        if (visitor.VisitorDepartureAt is not DateTime noticeEndsAt || noticeEndsAt <= _context.Clock.Now)
            return Conflict(new { message = "You can recommend a coworker during the three-day notice." });

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var provider = await _context.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == providerUserId);
        if (provider == null) return NotFound(new { message = "Visitor profile not found." });
        var replacement = await CancellationCoworkers(provider.ProviderId, provider.ServiceId, providerUserId)
            .FirstOrDefaultAsync(coworker => coworker.ProviderId == input.ReplacementProviderId);
        if (replacement == null) return BadRequest(new { message = "Choose an active coworker who offers your service." });

        int selected = await account
            .Where(u => u.VisitorDepartureAt > _context.Clock.Now && u.VisitorReplacementProviderId == null)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.VisitorReplacementProviderId, replacement.ProviderId));
        if (selected == 0) return Conflict(new { message = "The recommendation is already sent or the notice has ended." });

        var subscriptions = OpenVisitorSubscriptions(provider.ProviderId);
        var residentIds = await subscriptions.Select(s => s.ResidentId).Distinct().ToListAsync();
        if (residentIds.Count == 0) return Conflict(new { message = "There are no current residents to notify." });
        await subscriptions.Where(s => s.CancellationReplacementProviderId != null)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.CancellationReplacementProviderId, (int?)null));
        string service = await GetServiceName(provider.ServiceId) ?? "service";
        await SendReplacementRecommendations(providerUserId, replacement.ProviderId, provider.ServiceId, residentIds,
            $"{visitor.UserName} is leaving the app permanently. You can subscribe to {replacement.ProviderName} for {service} instead.",
            noticeEndsAt.Date.AddDays(1), HttpContext.RequestAborted);
        await transaction.CommitAsync();
        return Ok(new { message = $"Recommendation sent to {residentIds.Count} resident(s)." });
    }

    internal async Task CloseSettledVisitorAccounts(CancellationToken stoppingToken)
    {
        await _context.Users
            .Where(u => u.Role == "PROVIDER" && u.VisitorDepartureAt <= _context.Clock.Now && u.VisitorClosedAt == null
                && !_context.Subscriptions.Any(s => (s.Status == "ACTIVE" || s.Status == "PAUSED")
                    && _context.ServiceProviders.Any(p => p.ProviderId == s.ProviderId && p.UserId == u.UserId)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(u => u.VisitorClosedAt, _context.Clock.Now)
                .SetProperty(u => u.UserPassword, ""), stoppingToken);
    }

    private IQueryable<UserProfile> VisitorAccount(int userId) =>
        _context.Users.Where(u => u.UserId == userId && u.Role == "PROVIDER");

    private IQueryable<Subscription> OpenVisitorSubscriptions(int providerId) =>
        _context.Subscriptions.Where(s => s.ProviderId == providerId && (s.Status == "ACTIVE" || s.Status == "PAUSED"));

    private void AddDepartureNotification(int userId, string title, string message, string type) =>
        _context.Notifications.Add(new Notification { UserId = userId, Title = title, Message = message, Type = type });

    public sealed record VisitorDepartureInput(string Password);
    public sealed record VisitorDepartureRecommendationInput(string Password, int ReplacementProviderId);
}
