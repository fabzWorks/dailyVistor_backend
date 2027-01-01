// BACKEND DATA ACCESS: AttendanceController.Timeouts.cs

// Unconfirmed delivery records ke timeout status update karta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📌 ATTENDANCE TIMEOUT PROCESSOR
        // Rule 1: If resident did not confirm arrival/completion in 5 min -> mark RESIDENT absent.
        // Rule 2: If provider did not arrive during scheduled time slot -> mark PROVIDER absent.
        // Expired visit confirmations aur missed slots ko process karta hai.
        // Endpoint: Backend helper.
        internal async Task ProcessAttendanceTimeouts(int? targetSubscriptionId = null)
        {
            DateTime today = _clock.Today;
            TimeSpan nowTime = _clock.Now.TimeOfDay;

            // 1. Resident / Neighbour Confirmation Timeout (5 Minutes = 300 Seconds)
            // Also settles any past-day ARRIVED/COMPLETED rows that were never confirmed before midnight.
            DateTime confirmationCutoff = _clock.Now.AddMinutes(-5);
            var timedOut =
                from attendance in _context.AttendanceRecords
                join subscription in _context.Subscriptions on attendance.SubscriptionId equals subscription.SubscriptionId
                where attendance.AttendanceDate <= today && attendance.Status == "PENDING"
                    && (attendance.VisitStatus == "ARRIVED" || attendance.VisitStatus == "COMPLETED")
                    && (attendance.AttendanceDate < today || attendance.MarkedAt <= confirmationCutoff)
                    && (targetSubscriptionId == null || attendance.SubscriptionId == targetSubscriptionId)
                select new
                {
                    Attendance = attendance,
                    HasAlternate = _context.OutOfStationPeriods.Any(o => o.UserId == subscription.ResidentId
                        && o.UserRole == "RESIDENT" && o.Action == "ALTERNATE" && o.Status == "ACTIVE"
                        && (o.SubscriptionId == null || o.SubscriptionId == subscription.SubscriptionId)
                        && attendance.AttendanceDate >= o.StartDate && attendance.AttendanceDate <= o.EndDate)
                };
            await timedOut.ExecuteUpdateAsync(u => u
                .SetProperty(row => row.Attendance.Status, "ABSENT")
                .SetProperty(row => row.Attendance.VisitStatus, "TIMEOUT_ABSENT")
                .SetProperty(row => row.Attendance.MarkedBy, row => row.HasAlternate ? "NEIGHBOUR" : "RESIDENT")
                .SetProperty(row => row.Attendance.Notes, row => row.HasAlternate
                    ? "Neighbour absent (no confirmation within 5 minutes)"
                    : "Resident absent (no confirmation within 5 minutes)")
                .SetProperty(row => row.Attendance.UpdatedAt, _clock.Now));

            // Settle unfinished visits from past days. Today's delayed visits can still be completed.

            // 2a. Settle existing past PENDING rows as ABSENT when the day is over
            var blockedLateVisits = _context.LateVisits.Where(period => period.Status != "ACTIVE");
            await _context.AttendanceRecords
                .Where(row => row.AttendanceDate < today
                    && (row.Status == "PENDING" || (row.Status == "ABSENT" && row.VisitStatus == "DELAYED"))
                    && blockedLateVisits.Any(period => period.SubscriptionId == row.SubscriptionId && period.StartDate == row.AttendanceDate)
                    && (targetSubscriptionId == null || row.SubscriptionId == targetSubscriptionId))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(row => row.Status, "OUT_OF_STATION")
                    .SetProperty(row => row.VisitStatus, "PAUSED")
                    .SetProperty(row => row.IsSkipped, true)
                    .SetProperty(row => row.MarkedBy, "SYSTEM")
                    .SetProperty(row => row.Notes, "Late delivery was not approved")
                    .SetProperty(row => row.UpdatedAt, _context.Clock.Now));

            await _context.AttendanceRecords
                .Where(row => row.AttendanceDate < today
                    && ((row.Status == "PENDING" && new[] { "SCHEDULED", "UPCOMING", "NAVIGATING", "REQUESTED", "APPROVED" }.Contains(row.VisitStatus))
                        || ((row.Status == "PENDING" || row.Status == "ABSENT") && row.VisitStatus == "DELAYED"))
                    && row.IsSkipped != true && (targetSubscriptionId == null || row.SubscriptionId == targetSubscriptionId))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "ABSENT")
                    .SetProperty(row => row.VisitStatus, "MISSED_SLOT")
                    .SetProperty(row => row.MarkedBy, "SYSTEM")
                    .SetProperty(row => row.Notes, "No service delivered on this day (Auto-marked Absent)")
                    .SetProperty(row => row.UpdatedAt, _context.Clock.Now));

            // 2b. Load active subscriptions to:
            //     (i) Backfill any missing past scheduled days (start_date .. yesterday) as ABSENT / OUT_OF_STATION
            //     (ii) Flag today's passed slot as DELAYED (Running Late)

            var activeSubs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(s => s.Status == "ACTIVE" && s.StartDate <= today && (targetSubscriptionId == null || s.SubscriptionId == targetSubscriptionId))
                .Select(s => new
                {
                    subscription_id = s.SubscriptionId,
                    schedule = s.Schedule,
                    visit_time = s.VisitTime,
                    visit_end_time = s.VisitEndTime,
                    status = s.Status,
                    resident_id = s.ResidentId,
                    start_date = s.StartDate,
                    created_at = s.CreatedAt
                })
                .ToListAsync()).ToList();

            var lateVisits = await LoadLateVisitsOn(today);
            foreach (var sub in activeSubs)
            {
                int subId = (int)sub.subscription_id;
                int residentId = (int)sub.resident_id;
                string? sched = (string?)sub.schedule;
                string? endTimeStr = (string?)sub.visit_end_time;
                string? startTimeStr = (string?)sub.visit_time;

                // Determine start date for past-day backfill (capped to last 90 days for speed)
                DateTime subStart = today;
                if (sub.start_date != null)
                {
                    subStart = Convert.ToDateTime(sub.start_date).Date;
                }
                else if (sub.created_at != null)
                {
                    subStart = Convert.ToDateTime(sub.created_at).Date;
                }
                DateTime backfillStart = subStart < today.AddDays(-90) ? today.AddDays(-90) : subStart;

                // 2b-(i). Backfill missing past scheduled days (backfillStart .. yesterday)
                if (backfillStart < today)
                {
                    var existingDateRows = await _context.AttendanceRecords
                        .Where(row => row.SubscriptionId == subId && row.AttendanceDate >= backfillStart && row.AttendanceDate < today)
                        .Select(row => row.AttendanceDate)
                        .ToListAsync();
                    var existingDates = new HashSet<DateTime>(existingDateRows.Select(d => d.Date));

                    // Only a resident pause excuses the missed delivery from attendance.
                    var pauseRanges = await _context.OutOfStationPeriods
                        .Where(o => ((o.Action == "PAUSE" && (o.Status == "ACTIVE" || o.Status == "EXPIRED"))
                            || (o.Action == "LATE" && (o.Status == "PENDING" || o.Status == "DECLINED")))
                            && (o.SubscriptionId == null || o.SubscriptionId == subId)
                            && o.EndDate >= backfillStart && o.StartDate < today
                            && o.UserId == residentId && (o.UserRole == null || o.UserRole == "RESIDENT"))
                        .Select(o => new { o.StartDate, o.EndDate })
                        .ToListAsync();

                    for (DateTime d = backfillStart; d < today; d = d.AddDays(1))
                    {
                        if (!IsScheduledForDate(sched, d))
                        {
                            continue;
                        }

                        if (existingDates.Contains(d))
                        {
                            continue;
                        }

                        bool wasPaused = pauseRanges.Any(r => d >= r.StartDate.Date && d <= r.EndDate.Date);
                        await TryInsertAttendance(new Attendance
                        {
                            SubscriptionId = subId,
                            AttendanceDate = d,
                            Status = wasPaused ? "OUT_OF_STATION" : "ABSENT",
                            VisitStatus = wasPaused ? "PAUSED" : "MISSED_SLOT",
                            IsSkipped = wasPaused,
                            Notes = wasPaused ? "Service paused (Out of Station)"
                                : "No service delivered on this day (Auto-marked Absent)",
                            MarkedBy = "SYSTEM"
                        });
                    }
                }

                // 2b-(ii). Today's slot check (Running Late / DELAYED if past time slot)
                var lateVisit = lateVisits.GetValueOrDefault(subId);
                if (!IsScheduledForDate(sched, today) || lateVisit is { Status: not "ACTIVE" })
                {
                    continue;
                }

                // Check if resident paused this subscription for today
                bool isPausedByOos = await (from oos in _context.OutOfStationPeriods
                from s in _context.Subscriptions.Where(s => s.SubscriptionId == subId)
                where oos.UserId == s.ResidentId && oos.UserRole == "RESIDENT" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && oos.Action == "PAUSE" && oos.Status == "ACTIVE" && (today >= oos.StartDate && today <= oos.EndDate)
                select oos)
                    .CountAsync() > 0;

                if (isPausedByOos)
                {
                    continue;
                }

                // Check if provider paused this subscription for today
                bool isProvPaused = await (from oos in _context.OutOfStationPeriods
                join sp in _context.ServiceProviders on oos.UserId equals sp.UserId
                join s in _context.Subscriptions on sp.ProviderId equals s.ProviderId
                where s.SubscriptionId == subId && oos.UserRole == "PROVIDER" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && oos.Action == "PAUSE" && oos.Status == "ACTIVE" && (today >= oos.StartDate && today <= oos.EndDate)
                select oos)
                    .CountAsync() > 0;

                if (isProvPaused)
                {
                    continue;
                }

                var endTime = lateVisit?.LateVisitTo ?? ParseSlotTime(endTimeStr);
                var startTime = lateVisit?.LateVisitFrom ?? ParseSlotTime(startTimeStr);
                TimeSpan threshold = endTime ?? startTime ?? new TimeSpan(23, 59, 59);

                // Keep the visit open for delivery while counting a missed slot as absent.
                if (nowTime > threshold)
                {
                    var attendance = AttendanceOn(subId, today);
                    const string delayedNotes = "Scheduled slot passed (Running Late)";
                    var updated = await attendance
                        .Where(row => row.Status == "PENDING" && row.IsSkipped != true
                            && new[] { "SCHEDULED", "UPCOMING", "REQUESTED", "NAVIGATING", "APPROVED", "DELAYED" }.Contains(row.VisitStatus))
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(row => row.Status, "ABSENT")
                            .SetProperty(row => row.VisitStatus, "DELAYED")
                            .SetProperty(row => row.Notes, row => row.Notes ?? delayedNotes)
                            .SetProperty(row => row.UpdatedAt, _context.Clock.Now));

                    if (updated == 0 && !await attendance.AnyAsync())
                    {
                        await TryInsertAttendance(new Attendance
                        {
                            SubscriptionId = subId, AttendanceDate = today, Status = "ABSENT",
                            VisitStatus = "DELAYED", Notes = delayedNotes,
                            MarkedBy = "SYSTEM"
                        });
                    }
                }
            }
        }
    }
}
