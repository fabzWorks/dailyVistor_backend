// BACKEND DATA ACCESS: AttendanceController.Visits.cs

// Trip start, proximity, arrival aur confirmation ki updates save karta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📌 WHAT THIS FUNCTION DOES: Updates visit progress ("I am Arrived" ➔ "Completed").
        // 📥 INPUT: subscriptionId, visitDate, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), notes, markedBy.
        // Visit ka naya status aur notes save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> MarkVisitAttendance(int subscriptionId, DateTime visitDate, string visitStatus, string? status = null, string? notes = null, string? markedBy = null)
        {

            // Verify subscription exists, is ACTIVE, and is scheduled for visitDate
            var subInfo = (dynamic?)await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => new
                {
                    status = row.Status,
                    schedule = row.Schedule,
                    start_date = row.StartDate,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime
                })
                .FirstOrDefaultAsync();
            if (subInfo == null)
            {
                return 0;
            }
            string subStatus = (string)(subInfo.status ?? "");
            if (subStatus != "ACTIVE")
            {
                return 0;
            }
            string subSchedule = (string)(subInfo.schedule ?? "");
            if (!IsScheduledForDate(subSchedule, visitDate))
            {
                return -2;
            }
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > visitDate.Date)
            {
                return -3;
            }

            // Check if arriving or completing after the scheduled slot time (Late Arrival)
            var slotEnd = ParseSlotTime((string?)subInfo.visit_end_time);
            var slotStart = ParseSlotTime((string?)subInfo.visit_time);
            TimeSpan lateThreshold = slotEnd ?? slotStart ?? new TimeSpan(23, 59, 59);
            if (slotEnd == TimeSpan.Zero)
            {
                lateThreshold = slotStart.HasValue && slotStart.Value < TimeSpan.FromHours(12)
                    ? TimeSpan.FromHours(12)
                    : TimeSpan.FromDays(1);
            }
            bool isLate = visitDate.Date == _clock.Today && _clock.Now.TimeOfDay > lateThreshold;

            string effectiveVisitStatus = visitStatus;
            string? effectiveNotes = notes;

            if (isLate)
            {
                if (visitStatus == "APPROVED")
                {
                    effectiveVisitStatus = "LATE";
                    if (string.IsNullOrWhiteSpace(notes))
                    {
                        effectiveNotes = "Delivered late (after scheduled time slot)";
                    }
                }
                else if (visitStatus == "ARRIVED")
                {
                    if (string.IsNullOrWhiteSpace(notes))
                    {
                        effectiveNotes = "Arrived late (after scheduled time slot)";
                    }
                }
                else if (visitStatus == "COMPLETED")
                {
                    if (string.IsNullOrWhiteSpace(notes))
                    {
                        effectiveNotes = "Delivered late (after scheduled time slot)";
                    }
                }
            }

            // 1. Determine attendance status: If Approved or LATE, attendance is PRESENT. If Declined, TIMEOUT_ABSENT, or MISSED_SLOT, ABSENT. If ARRIVED, ARRIVAL_APPROVED, or COMPLETED, PENDING (awaiting resident confirmation).
            string finalStatus = status ?? ((effectiveVisitStatus == "APPROVED" || effectiveVisitStatus == "LATE" || effectiveVisitStatus == "APPROVED_LATE") ? "PRESENT" : (effectiveVisitStatus == "DECLINED" || effectiveVisitStatus == "TIMEOUT_ABSENT" || effectiveVisitStatus == "MISSED_SLOT" ? "ABSENT" : "PENDING"));
            string finalMarkedBy = !string.IsNullOrWhiteSpace(markedBy) ? markedBy.ToUpperInvariant() : "PROVIDER";
            if (finalMarkedBy != "PROVIDER" && finalMarkedBy != "RESIDENT" && finalMarkedBy != "NEIGHBOUR" && finalMarkedBy != "SYSTEM")
            {
                finalMarkedBy = "PROVIDER";
            }

            var attendance = AttendanceOn(subscriptionId, visitDate);
            bool completed = effectiveVisitStatus == "COMPLETED";
            // Maujooda attendance row ka visit status update karta hai.
            // Endpoint: Backend helper.
            Task<int> UpdateVisit()
            {
                return attendance.ExecuteUpdateAsync(u => u
                    .SetProperty(a => a.VisitStatus, effectiveVisitStatus)
                    .SetProperty(a => a.Status, finalStatus)
                    .SetProperty(a => a.Notes, a => effectiveNotes ?? a.Notes)
                    .SetProperty(a => a.MarkedBy, finalMarkedBy)
                    .SetProperty(a => a.MarkedAt, _clock.Now)
                    .SetProperty(a => a.RequestedQuantity, a => completed ? null : a.RequestedQuantity)
                    .SetProperty(a => a.RequestedIsSkipped, a => completed ? null : a.RequestedIsSkipped)
                    .SetProperty(a => a.RequestedNotes, a => completed ? null : a.RequestedNotes)
                    .SetProperty(a => a.RequestedAt, a => completed ? null : a.RequestedAt));
            }

            int updated = await UpdateVisit();
            if (updated > 0)
            {
                return updated;
            }
            bool inserted = await TryInsertAttendance(new Attendance
            {
                SubscriptionId = subscriptionId, AttendanceDate = visitDate.Date, Status = finalStatus,
                VisitStatus = effectiveVisitStatus, Notes = effectiveNotes, MarkedBy = finalMarkedBy
            });
            return inserted ? 1 : await UpdateVisit();
        }

        // 📌 WHAT THIS FUNCTION DOES: Persists visit_status = 'NAVIGATING' (On the Way) in MySQL
        //    and sends a live notification to the resident (or redirected neighbour).
        // Delivery trip start karta hai aur resident ko update deta hai.
        // Endpoint: Backend helper.
        private async Task<object?> StartTripAttendance(int subscriptionId, string? lateReason = null)
        {
            string? reason = string.IsNullOrWhiteSpace(lateReason) ? null : lateReason.Trim();
            string tripNote = reason == null
                ? "Provider started delivery trip"
                : $"Provider started late delivery trip. Reason: {reason}";
            int rows = await MarkVisitAttendance(subscriptionId, _clock.Today, "NAVIGATING", "PENDING", tripNote, "PROVIDER");
            if (rows <= 0)
            {
                return null;
            }

            var info = await GetVisitRecipient(subscriptionId);

            if (info == null)
            {
                return new { subscriptionId, visitStatus = "NAVIGATING" };
            }

            int targetUserId = info.AltUserId != null && (int)info.AltUserId > 0 ? (int)info.AltUserId : (int)info.resident_id;
            string provName = (string)(info.ProviderName ?? "Provider");
            string srvName = (string)(info.ServiceName ?? "Service");
            string message = $"{provName} has started the trip for your {srvName}.";
            if (reason != null)
            {
                message += $" Sorry for the delay. Reason: {reason}";
            }

            {
                var model = new Notification
                {
                    UserId = targetUserId,
                    Title = "Visitor on the Way! 🚚",
                    Message = message,
                    Type = "ARRIVAL",
                    IsRead = false,
                    CreatedAt = _context.Clock.LocalTime.DateTime
                };
                _context.Notifications.Add(model);
                await _context.SaveChangesAsync();
            }

            return new { subscriptionId, visitStatus = "NAVIGATING", notifiedUserId = targetUserId };
        }

        // 📌 WHAT THIS FUNCTION DOES: Sends server-generated proximity alert to resident
        //    (or redirected neighbour) when provider is <= 10 min or within radius.
        // Distance aur ETA se resident ka proximity alert process karta hai.
        // Endpoint: Backend helper.
        private async Task<object?> SendProximityAlert(int subscriptionId, int etaMinutes, int distanceMeters)
        {
            var info = await GetVisitRecipient(subscriptionId);

            if (info == null)
            {
                return null;
            }

            int targetUserId = info.AltUserId != null && (int)info.AltUserId > 0 ? (int)info.AltUserId : (int)info.resident_id;
            string provName = (string)(info.ProviderName ?? "Provider");
            string srvName = (string)(info.ServiceName ?? "Service");
            string msg = $"{provName} ({srvName}) is about {Math.Max(1, etaMinutes)} min away ({Math.Max(10, distanceMeters)}m). You can leave an instruction now.";

            {
                var model = new Notification
                {
                    UserId = targetUserId,
                    Title = "Visitor is almost here 📍",
                    Message = msg,
                    Type = "ARRIVAL",
                    IsRead = false,
                    CreatedAt = _context.Clock.LocalTime.DateTime
                };
                _context.Notifications.Add(model);
                await _context.SaveChangesAsync();
            }

            return new { notified = true, targetUserId, message = msg };
        }
        // Subscription ke provider aur resident ki details parhta hai.
        // Endpoint: Backend helper.
        private async Task<dynamic?> GetVisitRecipient(int subscriptionId)
        {
            var today = _clock.Today;
            return await (
                from subscription in _context.Subscriptions
                join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                join user in _context.Users on provider.UserId equals user.UserId
                join service in _context.Services on subscription.ServiceId equals service.ServiceId
                where subscription.SubscriptionId == subscriptionId
                select new
                {
                    resident_id = subscription.ResidentId,
                    ProviderName = user.UserName,
                    ServiceName = service.Service,
                    AltUserId = _context.OutOfStationPeriods
                        .Where(o => o.UserId == subscription.ResidentId && o.UserRole == "RESIDENT"
                            && o.Action == "ALTERNATE" && o.Status == "ACTIVE"
                            && (o.SubscriptionId == null || o.SubscriptionId == subscription.SubscriptionId)
                            && today >= o.StartDate && today <= o.EndDate)
                        .Select(o => o.AlternateUserId).FirstOrDefault()
                }).FirstOrDefaultAsync();
        }

    }
}
