// =====================================================
// FILE: AttendanceController.Visits.cs
// PURPOSE: Delivery ka visit status aur date record karo aur views refresh karo. Provider ke trip start action se selected subscription ki trip state backend mein record karo. Navigation ke estimate se nearby update trigger karo aur Resident notification ka flow chalao.
// SCREEN / FEATURE: Attendance visit status, Start delivery trip, Delivery proximity alert
// PARENT / CALLER: AttendanceController.cs, Program.cs dependency injection
// RELATED FRONTEND: useCommunityData.js, communityService.js
// BACKEND CONTROLLER: AttendanceController.cs
// BACKEND DATA ACCESS: AttendanceController.Visits.cs
// DATABASE TABLES: Subscription, Attendance, ServiceProvider, User, Service, OutOfStation, Notification
// API ENDPOINTS: POST /api/attendance/visit, POST /api/attendance/start-trip, POST /api/attendance/proximity-alert
// FUNCTIONALITIES: MarkVisit, StartTrip, SendProximityAlert
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Trip start, proximity, arrival aur confirmation ki updates save karta hai.

// 🎓 BEGINNER GUIDE — REPOSITORIE: AttendanceController.Visits.cs
// 📖 Role in Architecture: Runs plain, readable MySQL SQL queries using Dapper to read/save data in the FYP2 database.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📌 WHAT THIS FUNCTION DOES: Updates visit progress ("I am Arrived" ➔ "Completed").
        // 📥 INPUT: subscriptionId, visitDate, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), notes, markedBy.
        // 💾 DATABASE: Updates or Inserts into Attendance table. Sets status = 'PRESENT' on complete.
        // 📤 OUTPUT: Number of rows affected (1).
        // 📱 USED IN SCREEN: Visitor Home (Start / Arrived / Complete) & Resident Home (Approve / Confirm Delivery)
        // PURPOSE: Delivery ka visit status aur date record karo aur views refresh karo.
        // DATA SOURCE: Caller arguments (int subscriptionId, DateTime visitDate, string visitStatus, string? status = null, string? notes = null, string? markedBy = null) deta hai. SQL data Subscription, Attendance se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → MarkVisit, useCommunityData.js → useCommunityData, useCommunityData.js → updateDelivery, communityService.js → updateDeliveryStatus.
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
            if (subInfo == null) return 0;
            string subStatus = (string)(subInfo.status ?? "");
            if (subStatus != "ACTIVE") return 0;
            string subSchedule = (string)(subInfo.schedule ?? "");
            if (!IsScheduledForDate(subSchedule, visitDate)) return -2;
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > visitDate.Date) return -3;

            // Check if arriving or completing after the scheduled slot time (Late Arrival)
            var slotEnd = ParseSlotTime((string?)subInfo.visit_end_time);
            var slotStart = ParseSlotTime((string?)subInfo.visit_time);
            TimeSpan lateThreshold = slotEnd ?? slotStart ?? new TimeSpan(23, 59, 59);
            bool isLate = visitDate.Date == _clock.Today && _clock.Now.TimeOfDay > lateThreshold;

            string effectiveVisitStatus = visitStatus;
            string? effectiveNotes = notes;

            if (isLate)
            {
                if (visitStatus == "APPROVED")
                {
                    effectiveVisitStatus = "LATE";
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Delivered late (after scheduled time slot)";
                }
                else if (visitStatus == "ARRIVED")
                {
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Arrived late (after scheduled time slot)";
                }
                else if (visitStatus == "COMPLETED")
                {
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Delivered late (after scheduled time slot)";
                }
            }

            // 1. Determine attendance status: If Approved or LATE, attendance is PRESENT. If Declined, TIMEOUT_ABSENT, or MISSED_SLOT, ABSENT. If ARRIVED, ARRIVAL_APPROVED, or COMPLETED, PENDING (awaiting resident confirmation).
            string finalStatus = status ?? ((effectiveVisitStatus == "APPROVED" || effectiveVisitStatus == "LATE" || effectiveVisitStatus == "APPROVED_LATE") ? "PRESENT" : (effectiveVisitStatus == "DECLINED" || effectiveVisitStatus == "TIMEOUT_ABSENT" || effectiveVisitStatus == "MISSED_SLOT" ? "ABSENT" : "PENDING"));
            string finalMarkedBy = !string.IsNullOrWhiteSpace(markedBy) ? markedBy.ToUpperInvariant() : "PROVIDER";
            if (finalMarkedBy != "PROVIDER" && finalMarkedBy != "RESIDENT" && finalMarkedBy != "NEIGHBOUR" && finalMarkedBy != "SYSTEM")
            {
                finalMarkedBy = "PROVIDER";
            }

            // PURPOSE: ATTENDANCE VISIT UPSERT ka backend qadam trace karna.
            // DATA SOURCE: subscriptionId, visitDate aur normalized visit/status fields.
            // WORKING: Attendance statement subscription/date ki row insert karta hai aur duplicate key par existing row update karta hai. Delivery list aur bill isi row se data parhte hain.
            // RELATED FILES: AttendanceController.Visits.cs → MarkVisit. Complete caller flow ke liye ATTENDANCE_MARK_VISIT search karo.
            var attendance = AttendanceOn(subscriptionId, visitDate);
            bool completed = effectiveVisitStatus == "COMPLETED";
            Task<int> UpdateVisit() => attendance.ExecuteUpdateAsync(u => u
                .SetProperty(a => a.VisitStatus, effectiveVisitStatus)
                .SetProperty(a => a.Status, finalStatus)
                .SetProperty(a => a.Notes, a => effectiveNotes ?? a.Notes)
                .SetProperty(a => a.MarkedBy, finalMarkedBy)
                .SetProperty(a => a.MarkedAt, _clock.Now)
                .SetProperty(a => a.RequestedQuantity, a => completed ? null : a.RequestedQuantity)
                .SetProperty(a => a.RequestedIsSkipped, a => completed ? null : a.RequestedIsSkipped)
                .SetProperty(a => a.RequestedNotes, a => completed ? null : a.RequestedNotes)
                .SetProperty(a => a.RequestedAt, a => completed ? null : a.RequestedAt));

            int updated = await UpdateVisit();
            if (updated > 0) return updated;
            bool inserted = await TryInsertAttendance(new Attendance
            {
                SubscriptionId = subscriptionId, AttendanceDate = visitDate.Date, Status = finalStatus,
                VisitStatus = effectiveVisitStatus, Notes = effectiveNotes, MarkedBy = finalMarkedBy
            });
            return inserted ? 1 : await UpdateVisit();
        }

        // 📱 USED IN SCREEN: Visitor Home Screen (VisitorHomeView — Start Work / Navigate) & Visitor Map Screen (VisitorMapView)
        // 📌 WHAT THIS FUNCTION DOES: Persists visit_status = 'NAVIGATING' (On the Way) in MySQL
        //    and sends a live notification to the resident (or redirected neighbour).
        // PURPOSE: Provider ke trip start action se selected subscription ki trip state backend mein record karo.
        // DATA SOURCE: Caller arguments (int subscriptionId) deta hai. SQL data Subscription, ServiceProvider, User, Service, OutOfStation, Notification se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.Visits.cs → MarkVisit, AttendanceController.cs → StartTrip, useCommunityData.js → useCommunityData, useCommunityData.js → beginTrip, communityService.js → startTrip.
        private async Task<object?> StartTripAttendance(int subscriptionId)
        {
            int rows = await MarkVisitAttendance(subscriptionId, _clock.Today, "NAVIGATING", "PENDING", "Provider started delivery trip", "PROVIDER");
            if (rows <= 0) return null;

            var info = await GetVisitRecipient(subscriptionId);

            if (info == null) return new { subscriptionId, visitStatus = "NAVIGATING" };

            int targetUserId = info.AltUserId != null && (int)info.AltUserId > 0 ? (int)info.AltUserId : (int)info.resident_id;
            string provName = (string)(info.ProviderName ?? "Provider");
            string srvName = (string)(info.ServiceName ?? "Service");

            // PURPOSE: MAP TRIP NOTIFICATION INSERT ka backend qadam trace karna.
            // DATA SOURCE: Subscription lookup se target user aur provider/service labels milte hain.
            // WORKING: Notification INSERT se Resident ko trip start event milta hai. Notification list API is row ko user ID se parhti hai.
            // RELATED FILES: AttendanceController.Visits.cs → StartTrip. Complete caller flow ke liye MAP_START_TRIP search karo.
            {
                var model = new Notification
                {
                    UserId = targetUserId,
                    Title = "Visitor on the Way! 🚚",
                    Message = (provName + " has started the trip for your " + srvName + "."),
                    Type = "ARRIVAL",
                    IsRead = false,
                    CreatedAt = _context.Clock.LocalTime.DateTime
                };
                _context.Notifications.Add(model);
                await _context.SaveChangesAsync();
            }

            return new { subscriptionId, visitStatus = "NAVIGATING", notifiedUserId = targetUserId };
        }

        // 📱 USED IN SCREEN: Visitor Map Screen (VisitorMapView — Auto 10-Min Proximity Alert)
        // 📌 WHAT THIS FUNCTION DOES: Sends server-generated proximity alert to resident
        //    (or redirected neighbour) when provider is <= 10 min or within radius.
        // PURPOSE: Navigation ke estimate se nearby update trigger karo aur Resident notification ka flow chalao.
        // DATA SOURCE: Caller arguments (int subscriptionId, int etaMinutes, int distanceMeters) deta hai. SQL data Subscription, ServiceProvider, User, Service, OutOfStation, Notification se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → ProximityAlert, useCommunityData.js → useCommunityData, useCommunityData.js → notifyNear, communityService.js → reportNear.
        private async Task<object?> SendProximityAlert(int subscriptionId, int etaMinutes, int distanceMeters)
        {
            var info = await GetVisitRecipient(subscriptionId);

            if (info == null) return null;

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
