// =====================================================
// FILE: SubscriptionController.Provider.cs
// PURPOSE: Resident aur provider ki subscription rows ko service screen ke products, schedule aur status mein badlo.
// SCREEN / FEATURE: Subscription list
// PARENT / CALLER: SubscriptionController.cs, PaymentController.cs, Program.cs dependency injection
// RELATED FRONTEND: SubscriptionPayments.jsx, useCommunityData.js, billingService.js, communityService.js
// BACKEND CONTROLLER: SubscriptionController.cs, PaymentController.cs
// BACKEND DATA ACCESS: SubscriptionController.Provider.cs, SubscriptionController.cs, PaymentController.cs
// DATABASE TABLES: Subscription, OutOfStation, ServiceProvider, Alternate, User, Service, Attendance, Payment
// API ENDPOINTS: GET /api/subscription/{id}, GET /api/subscriptions/{id}, GET /api/subscription/resident/{residentId}, GET /api/subscriptions/resident/{residentId}, GET /api/subscription/provider/{providerId}, GET /api/subscriptions/provider/{providerId}, GET /api/payments/subscription/{id}/unpaid, GET /api/subscriptions/resident/{id}, GET /api/subscriptions/provider/{id}, GET /api/payment/subscription/{subscriptionId}/unpaid, GET /api/payments/subscription/{subscriptionId}/unpaid
// FUNCTIONALITIES: GetByProvider
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Provider ke resident aur service subscription records parhta hai.

// 🎓 BEGINNER GUIDE — SUBSCRIPTION REPOSITORY (PROVIDER QUERIES)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class SubscriptionController
    {
        private Task<UserProfile?> GetResidentContact(int userId)
        {
            return _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        }

        private Task<Address?> GetLatestAddress(int userId)
        {
            return _context.Addresses.Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId).FirstOrDefaultAsync();
        }

        private Task<string?> GetServiceName(int serviceId)
        {
            return _context.Services.Where(s => s.ServiceId == serviceId)
                .Select(s => s.Service).FirstOrDefaultAsync();
        }

        private Task<Attendance?> GetTodayAttendance(int subscriptionId)
        {
            return _context.AttendanceRecords.FirstOrDefaultAsync(a => a.SubscriptionId == subscriptionId
                && a.AttendanceDate == _context.Clock.Today);
        }

        private async Task<dynamic?> GetResidentLeave(int residentId, int subscriptionId)
        {
            var today = _context.Clock.Today;
            return await (
                from period in _context.OutOfStationPeriods
                from alternate in _context.Alternates.Where(a => a.AlternateId == period.AlternateId).DefaultIfEmpty()
                where period.UserId == residentId && period.UserRole == "RESIDENT" && period.Status == "ACTIVE"
                    && (period.SubscriptionId == null || period.SubscriptionId == subscriptionId)
                    && today >= period.StartDate && today <= period.EndDate
                orderby period.SubscriptionId descending
                select new
                {
                    OosAction = period.Action, OosStartDate = period.StartDate, OosEndDate = period.EndDate,
                    AlternateName = alternate.Name, AlternatePhone = alternate.Phone,
                    AlternateAddress = alternate.Address, AlternateUserId = period.AlternateUserId
                }).FirstOrDefaultAsync();
        }

        // 📌 FUNCTION 3: Get all client subscriptions for a visitor / provider
        // 📥 INPUT: providerId (e.g. 4)
        // 💾 DATABASE:
        //    Step 1: SELECT * FROM Subscription WHERE provider_id = @providerId
        //    Step 2: In a loop, look up resident name, address, service, and attendance
        // 📤 OUTPUT: List of households assigned to this visitor
        // 📱 USED IN SCREEN: Visitor Home, Activity, Schedule & Profile Screens
        // PURPOSE: Resident aur provider ki subscription rows ko service screen ke products, schedule aur status mein badlo.
        // DATA SOURCE: Caller arguments (int providerId) deta hai. SQL data Subscription, OutOfStation, ServiceProvider, Alternate, User se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → GetByProvider, SubscriptionController.cs → GetById, SubscriptionController.cs → GetByResident, SubscriptionController.cs → GetById, SubscriptionController.cs → GetByResident, SubscriptionPayments.jsx → SubscriptionPayments.
        private async Task<IEnumerable<dynamic>> GetByProviderSubscription(int providerId)
        {
            await _attController.ProcessAttendanceTimeouts();
            var resultList = new List<dynamic>();

            // Provider IDs and user IDs are separate keys.

            var subs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(s => s.ProviderId == providerId && s.Status.ToUpper() == "ACTIVE")
                .OrderByDescending(s => s.SubscriptionId)
                .Select(s => new
                {
                    subscription_id = s.SubscriptionId,
                    request_id = s.RequestId,
                    resident_id = s.ResidentId,
                    provider_id = s.ProviderId,
                    service_id = s.ServiceId,
                    address_id = s.AddressId,
                    start_date = s.StartDate,
                    schedule = s.Schedule,
                    visit_time = s.VisitTime,
                    visit_end_time = s.VisitEndTime,
                    daily_rate = s.DailyRate,
                    product_details = s.ProductDetails,
                    status = s.Status,
                    created_at = s.CreatedAt,
                    pending_product_details = s.PendingProductDetails,
                    pending_daily_rate = s.PendingDailyRate,
                    plan_change_status = s.PlanChangeStatus,
                    plan_change_notes = s.PlanChangeNotes,
                    plan_change_requested_at = s.PlanChangeRequestedAt,
                    last_payment_date = s.LastPaymentDate,
                    payment_request_status = s.PaymentRequestStatus,
                    payment_requested_amount = s.PaymentRequestedAmount,
                    payment_requested_at = s.PaymentRequestedAt
                })
                .ToListAsync()).ToList();

            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                int resId = (int)sub.resident_id;
                int srvId = (int)sub.service_id;
                int actualProvId = (int)sub.provider_id;

                // Prefer leave for this subscription over leave for all subscriptions.
                var provOos = (dynamic?)await (from oos in _context.OutOfStationPeriods
                join provider in _context.ServiceProviders on oos.UserId equals provider.UserId
                from alt in _context.Alternates.Where(alt => oos.AlternateId == alt.AlternateId).DefaultIfEmpty()
                where provider.ProviderId == providerId && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate)
                orderby oos.SubscriptionId descending
                select new { OosAction = oos.Action, AlternateName = alt.Name, AlternatePhone = alt.Phone })
                    .FirstOrDefaultAsync();
                string? providerOosAction = provOos != null ? (string?)provOos.OosAction : null;
                string? providerAltName = provOos != null ? (string?)provOos.AlternateName : null;
                string? providerAltPhone = provOos != null ? (string?)provOos.AlternatePhone : null;

                // Look up resident name and phone
                var resUser = await GetResidentContact(resId);

                // Look up resident address
                var resAddr = await GetLatestAddress(resId);

                // Look up service name
                string serviceName = await GetServiceName(srvId) ?? "Service";

                // Look up today's attendance status
                var todayAtt = await GetTodayAttendance(subId);

                // Check if resident is Out-of-Station (vacation) for this specific subscription (or globally)
                var resOos = await GetResidentLeave(resId, subId);

                // Look up provider rating
                decimal provRating = await _context.ServiceProviders
                    .Where(row => row.ProviderId == actualProvId)
                    .Select(row => (decimal?)row.Rating)
                    .FirstOrDefaultAsync() ?? 4.8m;

                decimal resLat = 33.65411671m;
                decimal resLon = 73.08904356m;
                string resArea = "Islamabad";
                if (resAddr != null)
                {
                    try {
                        resLat = resAddr.Latitude;
                        resLon = resAddr.Longitude;
                        if (resAddr.Area != null) resArea = (string)resAddr.Area;
                    } catch {}
                }

                decimal altLat = resLat;
                decimal altLon = resLon;
                string altAddress = "Neighbour House";
                if (resOos != null)
                {
                    try {
                        if (resOos.AlternateAddress != null) altAddress = (string)resOos.AlternateAddress;
                        if (resOos.AlternateUserId != null)
                        {
                            int altUid = (int)resOos.AlternateUserId;
                            var altAddr = await GetLatestAddress(altUid);
                            if (altAddr != null)
                            {
                                altLat = altAddr.Latitude;
                                altLon = altAddr.Longitude;
                                if (altAddr.Area != null) altAddress = (string)altAddr.Area;
                            }
                        }
                    } catch {}
                }

                resultList.Add(new
                {
                    SubscriptionId = subId,
                    RequestId = (int?)sub.request_id,
                    ResidentId = resId,
                    ResidentName = resUser != null ? (string)resUser.UserName : "Resident",
                    ResidentContact = resUser != null ? resUser.ContactNo : "",
                    ResidentAddress = resArea,
                    ResidentLatitude = resLat,
                    ResidentLongitude = resLon,
                    ProviderId = actualProvId,
                    ProviderUserId = (int?)null,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    Schedule = (string)(sub.schedule ?? "Daily"),
                    VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    DailyRate = (decimal)sub.daily_rate,
                    StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                    Status = (string)sub.status,
                    CreatedAt = sub.created_at,
                    PendingProductDetails = (string?)sub.pending_product_details,
                    PendingDailyRate = (decimal?)sub.pending_daily_rate,
                    PlanChangeStatus = (string)(sub.plan_change_status ?? "NONE"),
                    PlanChangeNotes = (string?)sub.plan_change_notes,
                    PlanChangeRequestedAt = sub.plan_change_requested_at,
                    LastPaymentDate = sub.last_payment_date,
                    PaymentRequestStatus = (string)(sub.payment_request_status ?? "NONE"),
                    PaymentRequestedAmount = (decimal)(sub.payment_requested_amount ?? 0.00m),
                    PaymentRequestedAt = sub.payment_requested_at,
                    ProviderRating = provRating,
                    IsOutOfStation = resOos != null ? 1 : 0,
                    OosAction = resOos != null ? (string?)resOos.OosAction : null,
                    OosStartDate = resOos != null ? resOos.OosStartDate : null,
                    OosEndDate = resOos != null ? resOos.OosEndDate : null,
                    AlternateName = resOos != null ? (string?)resOos.AlternateName : null,
                    AlternatePhone = resOos != null ? (string?)resOos.AlternatePhone : null,
                    AlternateAddress = altAddress,
                    AlternateLatitude = altLat,
                    AlternateLongitude = altLon,
                    VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                    AttendanceStatus = todayAtt != null ? (string)todayAtt.Status : "PENDING",
                    TodayInstructions = (string?)null,
                    AlternateUserId = resOos != null ? (int?)resOos.AlternateUserId : null,
                    IsProviderDelegated = 0,
                    DelegatedFromProviderName = (string?)null,
                    ProviderIsOutOfStation = providerOosAction != null ? 1 : 0,
                    ProviderOosAction = providerOosAction,
                    ProviderAlternateName = providerAltName,
                    ProviderAlternatePhone = providerAltPhone
                });
            }

            // -------------------------------------------------------------
            // STEP 2: Check if another provider delegated their deliveries to this provider
            // -------------------------------------------------------------
            int currentProvUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();
            if (currentProvUserId == 0) currentProvUserId = providerId;

            var activeProvDelegations = await (
                from period in _context.OutOfStationPeriods
                join user in _context.Users on period.UserId equals user.UserId
                from provider in _context.ServiceProviders.Where(p => p.UserId == user.UserId).DefaultIfEmpty()
                where period.UserRole == "PROVIDER" && period.Action == "ALTERNATE" && period.Status == "ACTIVE"
                    && _context.Clock.Today >= period.StartDate && _context.Clock.Today <= period.EndDate
                    && (period.AlternateUserId == currentProvUserId || _context.ServiceProviders
                        .Any(p => p.ProviderId == providerId && p.UserId == period.AlternateUserId))
                select new
                {
                    OriginalProviderUserId = period.UserId, DelegatedSubscriptionId = period.SubscriptionId,
                    OriginalProviderName = user.UserName, OriginalProviderPhone = user.ContactNo,
                    OriginalProviderId = (int?)provider.ProviderId
                }).ToListAsync();
            var addedDelegatedProvSubIds = new HashSet<int>();

            foreach (var del in activeProvDelegations)
            {
                int origUserId = (int)del.OriginalProviderUserId;
                int? delSubId = del.DelegatedSubscriptionId != null ? (int?)del.DelegatedSubscriptionId : null;
                string origName = (string)del.OriginalProviderName;
                int? origProvId = del.OriginalProviderId != null ? (int?)del.OriginalProviderId : null;

                var origSubs = (IEnumerable<dynamic>)await (from s in _context.Subscriptions
                from sp in _context.ServiceProviders.Where(sp => s.ProviderId == sp.ProviderId).DefaultIfEmpty()
                where (s.ProviderId == origProvId || sp.UserId == origUserId) && s.Status.ToUpper() == "ACTIVE" && s.StartDate <= _context.Clock.Today && (delSubId == null || s.SubscriptionId == delSubId)
                select new
                    {
                        subscription_id = s.SubscriptionId,
                        request_id = s.RequestId,
                        resident_id = s.ResidentId,
                        provider_id = s.ProviderId,
                        service_id = s.ServiceId,
                        address_id = s.AddressId,
                        start_date = s.StartDate,
                        schedule = s.Schedule,
                        visit_time = s.VisitTime,
                        visit_end_time = s.VisitEndTime,
                        daily_rate = s.DailyRate,
                        product_details = s.ProductDetails,
                        status = s.Status,
                        created_at = s.CreatedAt,
                        pending_product_details = s.PendingProductDetails,
                        pending_daily_rate = s.PendingDailyRate,
                        plan_change_status = s.PlanChangeStatus,
                        plan_change_notes = s.PlanChangeNotes,
                        plan_change_requested_at = s.PlanChangeRequestedAt,
                        last_payment_date = s.LastPaymentDate,
                        payment_request_status = s.PaymentRequestStatus,
                        payment_requested_amount = s.PaymentRequestedAmount,
                        payment_requested_at = s.PaymentRequestedAt
                    })
                    .ToListAsync();

                foreach (var sub in origSubs)
                {
                    int subId = (int)sub.subscription_id;
                    if (!addedDelegatedProvSubIds.Add(subId)) continue;
                    int resId = (int)sub.resident_id;
                    int srvId = (int)sub.service_id;
                    int actualProvId = (int)sub.provider_id;

                    var resUser = await GetResidentContact(resId);

                    var resAddr = await GetLatestAddress(resId);

                    string serviceName = await GetServiceName(srvId) ?? "Service";

                    var todayAtt = await GetTodayAttendance(subId);

                    var resOos = await GetResidentLeave(resId, subId);

                    decimal resLat = 33.65411671m;
                    decimal resLon = 73.08904356m;
                    string resArea = "Islamabad";
                    if (resAddr != null)
                    {
                        try {
                            resLat = resAddr.Latitude;
                            resLon = resAddr.Longitude;
                            if (resAddr.Area != null) resArea = (string)resAddr.Area;
                        } catch {}
                    }

                    decimal altLat = resLat;
                    decimal altLon = resLon;
                    string altAddress = "Neighbour House";
                    if (resOos != null)
                    {
                        try {
                            if (resOos.AlternateAddress != null) altAddress = (string)resOos.AlternateAddress;
                            if (resOos.AlternateUserId != null)
                            {
                                int altUid = (int)resOos.AlternateUserId;
                                var altAddr = await GetLatestAddress(altUid);
                                if (altAddr != null)
                                {
                                    altLat = altAddr.Latitude;
                                    altLon = altAddr.Longitude;
                                    if (altAddr.Area != null) altAddress = (string)altAddr.Area;
                                }
                            }
                        } catch {}
                    }

                    resultList.Add(new
                    {
                        SubscriptionId = subId,
                        RequestId = (int?)sub.request_id,
                        ResidentId = resId,
                        ResidentName = resUser != null ? (string)resUser.UserName : "Resident",
                        ResidentContact = resUser != null ? resUser.ContactNo : "",
                        ResidentAddress = resArea,
                        ResidentLatitude = resLat,
                        ResidentLongitude = resLon,
                        ProviderId = actualProvId,
                        ProviderUserId = (int?)null,
                        ServiceId = srvId,
                        ServiceName = serviceName,
                        ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                        Schedule = (string)(sub.schedule ?? "Daily"),
                        VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                        VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                        DailyRate = (decimal)sub.daily_rate,
                        StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                        Status = (string)sub.status,
                        CreatedAt = sub.created_at,
                        PendingProductDetails = (string?)sub.pending_product_details,
                        PendingDailyRate = (decimal?)sub.pending_daily_rate,
                        PlanChangeStatus = (string)(sub.plan_change_status ?? "NONE"),
                        PlanChangeNotes = (string?)sub.plan_change_notes,
                        PlanChangeRequestedAt = sub.plan_change_requested_at,
                        LastPaymentDate = sub.last_payment_date,
                        PaymentRequestStatus = (string)(sub.payment_request_status ?? "NONE"),
                        PaymentRequestedAmount = (decimal)(sub.payment_requested_amount ?? 0.00m),
                        PaymentRequestedAt = sub.payment_requested_at,
                        ProviderRating = 4.8m,
                        IsOutOfStation = resOos != null ? 1 : 0,
                        OosAction = resOos != null ? (string?)resOos.OosAction : null,
                        OosStartDate = resOos != null ? resOos.OosStartDate : null,
                        OosEndDate = resOos != null ? resOos.OosEndDate : null,
                        AlternateName = resOos != null ? (string?)resOos.AlternateName : null,
                        AlternatePhone = resOos != null ? (string?)resOos.AlternatePhone : null,
                        AlternateAddress = altAddress,
                        AlternateLatitude = altLat,
                        AlternateLongitude = altLon,
                        VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                        AttendanceStatus = todayAtt != null ? (string)todayAtt.Status : "PENDING",
                        TodayInstructions = (string?)null,
                        AlternateUserId = resOos != null ? (int?)resOos.AlternateUserId : null,
                        IsProviderDelegated = 1,
                        DelegatedFromProviderName = origName
                    });
                }
            }

            return resultList;
        }

    }
}
