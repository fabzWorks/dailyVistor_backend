using System.Globalization;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

public partial class OutOfStationController
{
    internal const string LateVisitRequestTitle = "Late Delivery Request";

    [HttpGet("late/user/{userId:int}")]
    public async Task<IActionResult> GetLateVisits(int userId)
    {
        var today = _context.Clock.Today;
        var now = _context.Clock.Now.TimeOfDay;
        var visits = await (
            from period in _context.LateVisits
            join sub in _context.Subscriptions on period.SubscriptionId equals (int?)sub.SubscriptionId
            join provider in _context.ServiceProviders on sub.ProviderId equals provider.ProviderId
            join resident in _context.Users on sub.ResidentId equals resident.UserId
            join service in _context.Services on sub.ServiceId equals service.ServiceId
            where sub.Status == "ACTIVE" && (provider.UserId == userId || sub.ResidentId == userId)
                && period.StartDate >= today.AddDays(-90)
            orderby period.StartDate, period.OosId
            select new
            {
                period.OosId,
                sub.SubscriptionId,
                ServiceDate = period.StartDate,
                period.LateVisitFrom,
                period.LateVisitTo,
                period.Status,
                period.CreatedAt,
                ResidentName = resident.UserName,
                ServiceName = service.Service,
                CanRespond = provider.UserId == userId && period.Status == "PENDING"
                    && (period.StartDate > today || (period.StartDate == today && period.LateVisitFrom > now)),
            }).ToListAsync();
        return Ok(visits);
    }

    [HttpPost("late/{id:int}/respond")]
    public async Task<IActionResult> RespondToLateVisit(int id, [FromBody] LateVisitResponse input)
    {
        var request = await (
            from period in _context.LateVisits
            join sub in _context.Subscriptions on period.SubscriptionId equals (int?)sub.SubscriptionId
            join provider in _context.ServiceProviders on sub.ProviderId equals provider.ProviderId
            join service in _context.Services on sub.ServiceId equals service.ServiceId
            where period.OosId == id && provider.UserId == input.ProviderUserId
            select new { sub.SubscriptionId, sub.ResidentId, period.StartDate, period.LateVisitFrom, period.LateVisitTo, ServiceName = service.Service })
            .FirstOrDefaultAsync();
        if (request == null) return NotFound(new { message = "Late delivery request not found for this provider." });

        await using var transaction = await _context.Database.BeginTransactionAsync();
        if (!await LockLateVisitSubscription(request.SubscriptionId))
            return Conflict(new { message = "This subscription is no longer active." });
        if (request.LateVisitFrom is not TimeSpan from || request.StartDate + from <= _context.Clock.Now)
            return Conflict(new { message = "The requested delivery time has already passed." });

        if (input.Accept && await _context.OutOfStationPeriods.AnyAsync(period =>
                period.UserId == input.ProviderUserId && period.UserRole == "PROVIDER" && period.Status == "ACTIVE"
                && (period.SubscriptionId == null || period.SubscriptionId == request.SubscriptionId)
                && period.StartDate <= request.StartDate && period.EndDate >= request.StartDate))
        {
            return Conflict(new { message = "Your Out of Station plan already covers this date." });
        }

        string status = input.Accept ? "ACTIVE" : "DECLINED";
        int changed = await _context.LateVisits.Where(period => period.OosId == id && period.Status == "PENDING")
            .ExecuteUpdateAsync(update => update.SetProperty(period => period.Status, status));
        if (changed == 0) return Conflict(new { message = "This late delivery request is no longer pending." });

        if (input.Accept)
        {
            await _context.AttendanceRecords.Where(a => a.SubscriptionId == request.SubscriptionId
                    && a.AttendanceDate == request.StartDate && (a.Status == "PENDING" || a.Status == "ABSENT")
                    && a.VisitStatus == "DELAYED")
                .ExecuteUpdateAsync(update => update.SetProperty(a => a.Status, "PENDING")
                    .SetProperty(a => a.VisitStatus, "UPCOMING"));
        }

        string date = request.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        string message = input.Accept
            ? $"Your {request.ServiceName} delivery on {date} is scheduled for {FormatVisitTime(from)}."
            : $"Your provider declined the requested time for {request.ServiceName} on {date}. That delivery is unscheduled.";
        _context.Notifications.Add(new Notification
        {
            UserId = request.ResidentId, Type = "OUT_OF_STATION",
            Title = input.Accept ? "Late Delivery Accepted" : "Late Delivery Declined", Message = message,
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { message });
    }

    private async Task<IActionResult> RequestLateVisit(int userId, string userRole, DateTime date, DateTime endDate, int? subscriptionId, string? time)
    {
        if (!string.Equals(userRole, "RESIDENT", StringComparison.OrdinalIgnoreCase) || subscriptionId == null
            || date != endDate || !TimeSpan.TryParseExact(time, @"hh\:mm", CultureInfo.InvariantCulture, out var visitFrom))
        {
            return BadRequest(new { message = "Select a new time for a resident's delivery date." });
        }

        if (date + visitFrom <= _context.Clock.Now)
            return BadRequest(new { message = "Choose a delivery time in the future." });

        await using var transaction = await _context.Database.BeginTransactionAsync();
        if (!await LockLateVisitSubscription(subscriptionId.Value, userId))
            return NotFound(new { message = "Active subscription not found for this resident." });

        var subscription = await _context.Subscriptions.AsNoTracking().SingleAsync(s => s.SubscriptionId == subscriptionId);
        if (subscription.StartDate > date || !AttendanceController.IsScheduledForDate(subscription.Schedule, date))
            return BadRequest(new { message = "This service has no regular delivery on that date." });

        var usualFrom = AttendanceController.ParseSlotTime(subscription.VisitTime) ?? TimeSpan.FromHours(7);
        var usualTo = AttendanceController.ParseSlotTime(subscription.VisitEndTime) ?? usualFrom.Add(TimeSpan.FromHours(1));
        var duration = usualTo > usualFrom ? usualTo - usualFrom : TimeSpan.FromHours(1);
        var visitTo = visitFrom + duration;
        if (visitFrom <= usualFrom || visitTo >= TimeSpan.FromDays(1))
            return BadRequest(new { message = "Choose a time later than the regular start that leaves room for the delivery on the same date." });

        bool hasPlan = await _context.OutOfStationPeriods.AnyAsync(period => period.UserId == userId
            && period.UserRole == "RESIDENT" && (period.SubscriptionId == null || period.SubscriptionId == subscriptionId)
            && period.StartDate <= date && period.EndDate >= date
            && (period.Status == "ACTIVE" || period.Status == "PENDING" || (period.Action == "LATE" && period.Status == "DECLINED")));
        if (hasPlan) return Conflict(new { message = "This delivery already has an Out of Station plan." });

        bool visitStarted = await _context.AttendanceRecords.AnyAsync(a => a.SubscriptionId == subscriptionId
            && a.AttendanceDate == date
            && ((a.Status != "PENDING" && !(a.Status == "ABSENT" && a.VisitStatus == "DELAYED")) || a.IsSkipped == true
                || (a.VisitStatus != "SCHEDULED" && a.VisitStatus != "UPCOMING" && a.VisitStatus != "DELAYED")));
        if (visitStarted) return Conflict(new { message = "This delivery already started or has a separate adjustment." });

        var providerUserId = await _context.ServiceProviders.Where(p => p.ProviderId == subscription.ProviderId)
            .Select(p => p.UserId).SingleAsync();
        var residentName = await _context.Users.Where(u => u.UserId == userId).Select(u => u.UserName).SingleAsync();
        var serviceName = await _context.Services.Where(s => s.ServiceId == subscription.ServiceId).Select(s => s.Service).SingleAsync();
        var period = new OutOfStation
        {
            UserId = userId, UserRole = "RESIDENT", SubscriptionId = subscriptionId,
            StartDate = date, EndDate = date, Action = "LATE", Status = "PENDING",
            LateVisitFrom = visitFrom, LateVisitTo = visitTo,
        };
        _context.OutOfStationPeriods.Add(period);
        _context.Notifications.Add(new Notification
        {
            UserId = providerUserId, Type = "OUT_OF_STATION", Title = LateVisitRequestTitle,
            Message = $"{residentName} is out of station and requests {serviceName} on {date:dd MMM yyyy} at {FormatVisitTime(visitFrom)}.",
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { message = "Late delivery request sent to the provider.", oosId = period.OosId });
    }

    private async Task<bool> LockLateVisitSubscription(int subscriptionId, int? residentId = null) =>
        await _context.Subscriptions
            .Where(s => s.SubscriptionId == subscriptionId && s.Status == "ACTIVE"
                && (residentId == null || s.ResidentId == residentId))
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.Status, s => s.Status)) > 0;

    private static string FormatVisitTime(TimeSpan time) =>
        DateTime.MinValue.Add(time).ToString("h:mm tt", CultureInfo.InvariantCulture);

    public sealed record LateVisitResponse(int ProviderUserId, bool Accept);
}
