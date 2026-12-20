// =====================================================
// FILE: AttendanceController.WeekdayAndActivity.cs
// PURPOSE: User ke attendance events ki history ko day aur role ke hisaab se dikhayo.
// SCREEN / FEATURE: Delivery activity
// PARENT / CALLER: AttendanceController.cs, Program.cs dependency injection
// RELATED FRONTEND: DeliveryActivity.jsx
// BACKEND CONTROLLER: AttendanceController.cs
// BACKEND DATA ACCESS: AttendanceController.WeekdayAndActivity.cs
// DATABASE TABLES: ServiceProvider, Address, Subscription, User, Service, Attendance
// API ENDPOINTS: GET /api/attendance/activity/{userId}
// FUNCTIONALITIES: GetProviderWeekdayTimeline, GetResidentWeekdaySchedule, GetUserActivity, ResolveDateForWeekday, CalculateHaversineMeters, FormatMinutes12Hour
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Weekday schedule aur activity view ke liye database rows banata hai.

// 🎓 BEGINNER GUIDE — ATTENDANCE REPOSITORY (WEEKDAY TIMELINE & ACTIVITY TAB)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📱 USED IN SCREEN: Visitor Home Screen (VisitorHomeView — Weekday Bar & Staggered Timeline)
        // 📌 WHAT THIS FUNCTION DOES: Returns deliveries for a selected weekday (Mon-Sun)
        //    with server-calculated Haversine distance (km) and 10-minute staggered times.
        // PURPOSE: Get Provider Weekday Timeline ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (int providerId, string dayName, double? originLat = null, double? originLng = null) deta hai. SQL data ServiceProvider, Address, Subscription, User, Service, Attendance se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.WeekdayAndActivity.cs → ResolveDateForWeekday, AttendanceController.WeekdayAndActivity.cs → CalculateHaversineMeters, AttendanceController.WeekdayAndActivity.cs → FormatMinutes12Hour, AttendanceController.cs → GetProviderWeekdayTimeline.
        private async Task<object> GetProviderWeekdayTimelineAttendance(int providerId, string dayName, double? originLat = null, double? originLng = null)
        {
            DateTime targetDate = ResolveDateForWeekday(dayName);
            bool isToday = targetDate.Date == _clock.Today;
            if (isToday) await ProcessAttendanceTimeouts();

            int currentProvUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();
            if (currentProvUserId == 0) currentProvUserId = providerId;

            // Resolve provider origin GPS from query or saved Address table
            double provLat = originLat ?? 33.65411671;
            double provLng = originLng ?? 73.08904356;
            if (!originLat.HasValue || !originLng.HasValue)
            {
                var provAddr = await _context.Addresses
                    .Where(row => row.UserId == currentProvUserId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { latitude = row.Latitude, longitude = row.Longitude })
                    .FirstOrDefaultAsync();
                if (provAddr != null)
                {
                    provLat = (double)provAddr.latitude;
                    provLng = (double)provAddr.longitude;
                }
            }

            var subs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ProviderId == providerId && row.Status.ToUpper() == "ACTIVE")
                .Select(row => new
                {
                    subscription_id = row.SubscriptionId,
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    address_id = row.AddressId,
                    start_date = row.StartDate,
                    schedule = row.Schedule,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime,
                    daily_rate = row.DailyRate,
                    product_details = row.ProductDetails,
                    status = row.Status,
                    created_at = row.CreatedAt,
                    pending_product_details = row.PendingProductDetails,
                    pending_daily_rate = row.PendingDailyRate,
                    plan_change_status = row.PlanChangeStatus,
                    plan_change_notes = row.PlanChangeNotes,
                    plan_change_requested_at = row.PlanChangeRequestedAt,
                    last_payment_date = row.LastPaymentDate,
                    payment_request_status = row.PaymentRequestStatus,
                    payment_requested_amount = row.PaymentRequestedAmount,
                    payment_requested_at = row.PaymentRequestedAt
                })
                .ToListAsync())
                .Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate))
                .Where(s => !isToday || s.start_date == null || Convert.ToDateTime(s.start_date).Date <= _clock.Today)
                .ToList();

            var items = new List<dynamic>();
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                int resId = (int)sub.resident_id;
                int srvId = (int)sub.service_id;

                var resident = (dynamic?)await _context.Users
                    .Where(row => row.UserId == resId)
                    .Select(row => new { user_name = row.UserName, contact_no = row.ContactNo })
                    .FirstOrDefaultAsync();
                var resAddr = (dynamic?)await _context.Addresses
                    .Where(row => row.UserId == resId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { area = row.Area, latitude = row.Latitude, longitude = row.Longitude })
                    .FirstOrDefaultAsync();
                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";
                var att = isToday
                    ? (dynamic?)await _context.AttendanceRecords
                        .Where(row => row.SubscriptionId == subId && row.AttendanceDate == _clock.Today)
                        .Select(row => new { visit_status = row.VisitStatus, status = row.Status, instructions = row.Instructions })
                        .FirstOrDefaultAsync()
                    : null;

                double targetLat = resAddr?.latitude != null ? Convert.ToDouble(resAddr.latitude) : 33.65411671;
                double targetLng = resAddr?.longitude != null ? Convert.ToDouble(resAddr.longitude) : 73.08904356;
                string area = resAddr?.area != null ? (string)resAddr.area : "Islamabad";
                double distKm = Math.Round(CalculateHaversineMeters(provLat, provLng, targetLat, targetLng) / 1000.0, 3);
                string visitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM");
                string visitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM");
                int baseMins = (int)(ParseSlotTime(visitTime)?.TotalMinutes ?? 420);

                items.Add(new
                {
                    SubscriptionId = subId,
                    ResidentId = resId,
                    ResidentName = resident != null ? (string)resident.user_name : "Resident",
                    ResidentAddress = area,
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = visitTime,
                    VisitEndTime = visitEndTime,
                    DistanceKm = distKm,
                    BaseMinutes = baseMins,
                    VisitStatus = att != null ? (string)(att.visit_status ?? "UPCOMING") : "UPCOMING",
                    AttendanceStatus = att != null ? (string)(att.status ?? "PENDING") : "PENDING",
                    Instructions = att != null ? (string?)att.instructions : null
                });
            }

            // Sort chronologically, then nearest first, and assign 10-minute staggered times
            var sorted = items
                .OrderBy(x => (int)x.BaseMinutes)
                .ThenBy(x => (double)x.DistanceKm)
                .ThenBy(x => (int)x.SubscriptionId)
                .ToList();

            var slotCounts = new Dictionary<int, int>();
            var deliveries = new List<object>();
            foreach (var item in sorted)
            {
                int bm = (int)item.BaseMinutes;
                int idx = slotCounts.ContainsKey(bm) ? slotCounts[bm] : 0;
                slotCounts[bm] = idx + 1;
                string staggered = FormatMinutes12Hour(bm + idx * 10);

                deliveries.Add(new
                {
                    item.SubscriptionId,
                    item.ResidentId,
                    item.ResidentName,
                    item.ResidentAddress,
                    item.ServiceName,
                    item.ProductDetails,
                    item.VisitTime,
                    item.VisitEndTime,
                    StaggeredTime = staggered,
                    item.DistanceKm,
                    item.VisitStatus,
                    item.AttendanceStatus,
                    item.Instructions
                });
            }

            return new
            {
                DayName = targetDate.ToString("dddd"),
                Date = targetDate.ToString("yyyy-MM-dd"),
                IsToday = isToday,
                TotalDeliveries = deliveries.Count,
                Deliveries = deliveries
            };
        }

        // 📱 USED IN SCREEN: Resident Home Screen (ResidentHomeView — Weekday Bar & Coming Services)
        // 📌 WHAT THIS FUNCTION DOES: Returns resident's active services scheduled on a weekday.
        // PURPOSE: Get Resident Weekday Schedule ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (int residentId, string dayName) deta hai. SQL data Subscription, ServiceProvider, User, Service, Attendance se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.WeekdayAndActivity.cs → ResolveDateForWeekday, AttendanceController.cs → GetResidentWeekdaySchedule.
        private async Task<object> GetResidentWeekdayScheduleAttendance(int residentId, string dayName)
        {
            DateTime targetDate = ResolveDateForWeekday(dayName);
            bool isToday = targetDate.Date == _clock.Today;
            if (isToday) await ProcessAttendanceTimeouts();

            var subs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ResidentId == residentId && row.Status.ToUpper() == "ACTIVE")
                .Select(row => new
                {
                    subscription_id = row.SubscriptionId,
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    address_id = row.AddressId,
                    start_date = row.StartDate,
                    schedule = row.Schedule,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime,
                    daily_rate = row.DailyRate,
                    product_details = row.ProductDetails,
                    status = row.Status,
                    created_at = row.CreatedAt,
                    pending_product_details = row.PendingProductDetails,
                    pending_daily_rate = row.PendingDailyRate,
                    plan_change_status = row.PlanChangeStatus,
                    plan_change_notes = row.PlanChangeNotes,
                    plan_change_requested_at = row.PlanChangeRequestedAt,
                    last_payment_date = row.LastPaymentDate,
                    payment_request_status = row.PaymentRequestStatus,
                    payment_requested_amount = row.PaymentRequestedAmount,
                    payment_requested_at = row.PaymentRequestedAt
                })
                .ToListAsync())
                .Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate))
                .Where(s => !isToday || s.start_date == null || Convert.ToDateTime(s.start_date).Date <= _clock.Today)
                .ToList();

            var services = new List<dynamic>();
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                int provId = (int)sub.provider_id;
                int srvId = (int)sub.service_id;

                var prov = (dynamic?)await (from sp in _context.ServiceProviders
                join u in _context.Users on sp.UserId equals u.UserId
                where sp.ProviderId == provId
                select new { ProviderName = u.UserName, ProviderContact = u.ContactNo })
                    .FirstOrDefaultAsync();
                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";
                var att = isToday
                    ? (dynamic?)await _context.AttendanceRecords
                        .Where(row => row.SubscriptionId == subId && row.AttendanceDate == _clock.Today)
                        .Select(row => new { visit_status = row.VisitStatus, status = row.Status, instructions = row.Instructions })
                        .FirstOrDefaultAsync()
                    : null;

                string visitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM");
                string visitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM");
                int baseMins = (int)(ParseSlotTime(visitTime)?.TotalMinutes ?? 420);

                services.Add(new
                {
                    SubscriptionId = subId,
                    ProviderId = provId,
                    ProviderName = prov != null ? (string)prov.ProviderName : "Provider",
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = visitTime,
                    VisitEndTime = visitEndTime,
                    BaseMinutes = baseMins,
                    VisitStatus = att != null ? (string)(att.visit_status ?? "UPCOMING") : "UPCOMING",
                    AttendanceStatus = att != null ? (string)(att.status ?? "PENDING") : "PENDING",
                    Instructions = att != null ? (string?)att.instructions : null
                });
            }

            var ordered = services.OrderBy(s => (int)s.BaseMinutes).ToList();
            return new
            {
                DayName = targetDate.ToString("dddd"),
                Date = targetDate.ToString("yyyy-MM-dd"),
                IsToday = isToday,
                TotalServices = ordered.Count,
                Services = ordered
            };
        }

        // 📱 USED IN SCREEN: Visitor Activity Tab (VisitorActivityView) & Resident Activity Tab (ResidentStatusView)
        // 📌 WHAT THIS FUNCTION DOES: Runs attendance timeouts and returns server-categorized
        //    Pending, Completed, and Delayed deliveries for today.
        // PURPOSE: User ke attendance events ki history ko day aur role ke hisaab se dikhayo.
        // DATA SOURCE: Caller arguments (int userId, string role) deta hai. SQL data ServiceProvider se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → GetActivity, DeliveryActivity.jsx → DeliveryActivity.
        private async Task<object> GetUserActivity(int userId, string role)
        {
            await ProcessAttendanceTimeouts();
            string roleUpper = (role ?? "RESIDENT").ToUpperInvariant();
            IEnumerable<dynamic> rawItems;

            if (roleUpper == "PROVIDER" || roleUpper == "VISITOR")
            {
                int provId = await _context.ServiceProviders
                    .Where(row => row.UserId == userId)
                    .Select(row => row.ProviderId)
                    .FirstOrDefaultAsync();
                rawItems = await GetTodayJobsForProvider(provId > 0 ? provId : userId, _clock.Today);
            }
            else
            {
                rawItems = await GetJobsForResident(userId, _clock.Today);
            }

            var pending = new List<dynamic>();
            var completed = new List<dynamic>();
            var delayed = new List<dynamic>();

            foreach (var item in rawItems)
            {
                string vs = ((string?)(item.VisitStatus ?? "UPCOMING") ?? "UPCOMING").ToUpperInvariant();
                string st = ((string?)(item.AttendanceStatus ?? "PENDING") ?? "PENDING").ToUpperInvariant();

                if (st == "PRESENT" || vs == "APPROVED" || vs == "COMPLETED" || vs == "LATE")
                {
                    completed.Add(item);
                }
                else if (vs == "DELAYED")
                {
                    delayed.Add(item);
                }
                else
                {
                    pending.Add(item);
                }
            }

            return new
            {
                Date = _clock.Today.ToString("yyyy-MM-dd"),
                PendingCount = pending.Count,
                CompletedCount = completed.Count,
                DelayedCount = delayed.Count,
                Pending = pending,
                Completed = completed,
                Delayed = delayed
            };
        }

        // PURPOSE: Resolve Date For Weekday ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (string dayName) deta hai.
        // WORKING: Return type DateTime.
        // RELATED FILES: —.
        private DateTime ResolveDateForWeekday(string dayName)
        {
            string lower = (dayName ?? "").Trim().ToLowerInvariant();
            DayOfWeek targetDow = _clock.Today.DayOfWeek;
            if (lower.StartsWith("mon")) targetDow = DayOfWeek.Monday;
            else if (lower.StartsWith("tue")) targetDow = DayOfWeek.Tuesday;
            else if (lower.StartsWith("wed")) targetDow = DayOfWeek.Wednesday;
            else if (lower.StartsWith("thu")) targetDow = DayOfWeek.Thursday;
            else if (lower.StartsWith("fri")) targetDow = DayOfWeek.Friday;
            else if (lower.StartsWith("sat")) targetDow = DayOfWeek.Saturday;
            else if (lower.StartsWith("sun")) targetDow = DayOfWeek.Sunday;

            int todayOffset = ((int)_clock.Today.DayOfWeek + 6) % 7; // Mon=0..Sun=6
            int targetOffset = ((int)targetDow + 6) % 7;
            return _clock.Today.AddDays(targetOffset - todayOffset);
        }

        // PURPOSE: Calculate Haversine Meters ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (double lat1, double lon1, double lat2, double lon2) deta hai.
        // WORKING: Return type double.
        // RELATED FILES: —.
        private static double CalculateHaversineMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                     + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                     * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        // PURPOSE: Format Minutes12 Hour ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (int totalMinutes) deta hai.
        // WORKING: Return type string.
        // RELATED FILES: —.
        private static string FormatMinutes12Hour(int totalMinutes)
        {
            int norm = ((totalMinutes % 1440) + 1440) % 1440;
            int h24 = norm / 60;
            int m = norm % 60;
            int h12 = h24 % 12 == 0 ? 12 : h24 % 12;
            return $"{h12}:{m:D2} {(h24 >= 12 ? "PM" : "AM")}";
        }
    }
}
