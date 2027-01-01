// BACKEND DATA ACCESS: AttendanceController.Queries.cs, PaymentController.cs, AttendanceController.cs

// Date ya subscription se delivery aur attendance rows nikalta hai.

using System.Globalization;
using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📌 WHAT THIS FUNCTION DOES: Gets monthly calendar attendance records for a subscription.
        //    - subscriptionId: The subscription to check.
        //    - year (optional): e.g. 2026.
        //    - month (optional): e.g. 2 (for February).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of daily attendance records for the calendar view.
        // Subscription ki date ya month ke hisaab se attendance parhta hai.
        // Endpoint: Backend helper.
        private async Task<IEnumerable<dynamic>> GetBySubscriptionAttendance(int subscriptionId, int? year = null, int? month = null)
        {
            await ProcessAttendanceTimeouts(subscriptionId);

            var records = await _context.AttendanceRecords
                .Where(row => row.SubscriptionId == subscriptionId && (year == null || row.AttendanceDate.Year == year) && (month == null || row.AttendanceDate.Month == month))
                .ToDictionaryAsync(row => row.AttendanceDate);
            var subscription = await _context.Subscriptions.SingleOrDefaultAsync(row => row.SubscriptionId == subscriptionId);
            if (subscription == null) return [];

            var today = _clock.Today;
            var leave = await _context.OutOfStationPeriods
                .Where(period => (period.SubscriptionId == null || period.SubscriptionId == subscriptionId)
                    && period.StartDate <= today && period.EndDate >= subscription.StartDate
                    && ((period.UserRole == "RESIDENT" && period.UserId == subscription.ResidentId
                            && (((period.Action == "PAUSE" || period.Action == "ALTERNATE")
                                    && (period.Status == "ACTIVE" || period.Status == "EXPIRED"))
                                || (period.Action == "ALTERNATE" && (period.Status == "PENDING" || period.Status == "DECLINED"))
                                || (period.Action == "LATE" && (period.Status == "PENDING" || period.Status == "DECLINED"))))
                        || (period.UserRole == "PROVIDER"
                            && ((period.Action == "PAUSE" && (period.Status == "ACTIVE" || period.Status == "EXPIRED"))
                                || (period.Action == "ALTERNATE" && (period.Status == "PENDING" || period.Status == "DECLINED")))
                            && _context.ServiceProviders.Any(provider => provider.ProviderId == subscription.ProviderId && provider.UserId == period.UserId))))
                .Select(period => new { period.StartDate, period.EndDate, IsResident = period.UserRole == "RESIDENT" })
                .ToListAsync();

            var residentLeaveDays = new HashSet<DateTime>();
            var visitorLeaveDays = new HashSet<DateTime>();
            foreach (var period in leave)
            {
                var days = period.IsResident ? residentLeaveDays : visitorLeaveDays;
                var firstDate = period.StartDate > subscription.StartDate ? period.StartDate : subscription.StartDate;
                var lastDate = period.EndDate < today ? period.EndDate : today;
                for (var date = firstDate; date <= lastDate; date = date.AddDays(1))
                {
                    if ((year == null || date.Year == year) && (month == null || date.Month == month)
                        && (records.ContainsKey(date) || IsScheduledForDate(subscription.Schedule, date)))
                        days.Add(date);
                }
            }

            return records.Keys.Union(residentLeaveDays).Union(visitorLeaveDays).OrderBy(date => date).Select(date =>
            {
                var row = records.GetValueOrDefault(date);
                // Keep completed delivery records for billing independently of the resident's leave status.
                string status = residentLeaveDays.Contains(date) ? "OUT_OF_STATION"
                    : row?.Status == "PRESENT" ? "PRESENT"
                    : visitorLeaveDays.Contains(date) || row?.VisitStatus == "DELAYED" ? "ABSENT"
                    : row?.Status ?? "PENDING";
                return new
                {
                    AttendanceId = row?.AttendanceId,
                    SubscriptionId = subscriptionId,
                    AttendanceDate = date,
                    Status = status,
                    VisitStatus = row?.VisitStatus ?? "PAUSED",
                    IsSkipped = row == null ? true : row.IsSkipped,
                    Quantity = row?.Quantity,
                    Notes = row?.Notes,
                    Instructions = row?.Instructions,
                    MarkedBy = row?.MarkedBy ?? "SYSTEM",
                    UpdatedAt = row?.UpdatedAt
                };
            });
        }

        // Find pending visit changes for a resident or the provider of that service.
        // User ki service-day change requests parhta hai.
        // Endpoint: Backend helper.
        private async Task<IEnumerable<dynamic>> GetAdjustmentRequestsAttendance(int userId)
        {
            return (IEnumerable<dynamic>)await (from a in _context.AttendanceRecords
            join s in _context.Subscriptions on a.SubscriptionId equals s.SubscriptionId
            join p in _context.ServiceProviders on s.ProviderId equals p.ProviderId
            join service in _context.Services on s.ServiceId equals service.ServiceId
            where a.VisitStatus == "REQUESTED" && s.Status == "ACTIVE" && (s.ResidentId == userId || p.UserId == userId)
            orderby a.AttendanceDate
            select new
                {
                    AttendanceId = a.AttendanceId,
                    SubscriptionId = a.SubscriptionId,
                    ServiceDate = a.AttendanceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Quantity = a.RequestedQuantity,
                    IsSkipped = a.RequestedIsSkipped,
                    Notes = a.RequestedNotes,
                    VisitFrom = s.VisitTime,
                    VisitTo = s.VisitEndTime,
                    CreatedAt = a.RequestedAt,
                    ServiceName = service.Service
                })
                .ToListAsync();
        }

        // 📌 WHAT THIS FUNCTION DOES: Gets today's delivery jobs for a provider's route.
        //    - providerId: The service provider's ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of households to deliver to today with current visit status.
        // Provider ke liye selected date ki jobs aur visit status banata hai.
        // Endpoint: Backend helper.
        private async Task<IEnumerable<dynamic>> GetTodayJobsForProvider(int providerId, DateTime? date = null)
        {
            if (date == null || date.Value.Date <= _clock.Today)
            {
                await ProcessAttendanceTimeouts();
            }
            DateTime today = date?.Date ?? _clock.Today;
            var acceptedExtraIds = await GetAcceptedExtraServiceSubscriptionIds(today);
            var lateVisits = await LoadLateVisitsOn(today);

            // Step 1: Get active subscriptions for this provider scheduled for today (respecting start date)
            var subs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ProviderId == providerId && row.Status == "ACTIVE" && row.StartDate <= today)
                .OrderBy(row => row.VisitTime)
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
                .ToListAsync()).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), today) || acceptedExtraIds.Contains((int)s.subscription_id)).ToList();

            int currentProvUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();
            if (currentProvUserId == 0)
            {
                currentProvUserId = providerId;
            }

            // Check which subscriptions of this provider are out-of-station (paused or transferred) today
            var selfOosRows = ((IEnumerable<dynamic>)await (from oos in _context.OutOfStationPeriods
            join sp in _context.ServiceProviders on oos.UserId equals sp.UserId
            where (sp.ProviderId == providerId || oos.UserId == currentProvUserId) && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (today >= oos.StartDate && today <= oos.EndDate)
            select new { SubId = oos.SubscriptionId })
                .ToListAsync()).ToList();

            bool isGlobalSelfOos = selfOosRows.Any(r => r.SubId == null);
            var oosSubIds = new HashSet<int>(selfOosRows.Where(r => r.SubId != null).Select(r => (int)r.SubId));

            if (isGlobalSelfOos)
            {
                subs.Clear(); // Primary provider is on full leave
            }
            else if (oosSubIds.Count > 0)
            {
                subs = subs.Where(s => !oosSubIds.Contains((int)s.subscription_id)).ToList();
            }

            // Get delegated jobs from other providers who are out of station (scoped by subscription_id when set)
            var delegatedJobs =
                from subscription in _context.Subscriptions
                join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                join user in _context.Users on provider.UserId equals user.UserId
                where subscription.Status == "ACTIVE" && subscription.StartDate <= today
                    && _context.OutOfStationPeriods.Any(o => o.UserId == provider.UserId
                        && o.UserRole == "PROVIDER" && o.Action == "ALTERNATE" && o.Status == "ACTIVE"
                        && (o.SubscriptionId == null || o.SubscriptionId == subscription.SubscriptionId)
                        && today >= o.StartDate && today <= o.EndDate
                        && (o.AlternateUserId == currentProvUserId || _context.ServiceProviders
                            .Any(recipient => recipient.ProviderId == providerId && recipient.UserId == o.AlternateUserId)))
                orderby subscription.VisitTime
                select new
                {
                    subscription_id = subscription.SubscriptionId, resident_id = subscription.ResidentId,
                    provider_id = subscription.ProviderId, service_id = subscription.ServiceId,
                    schedule = subscription.Schedule, visit_time = subscription.VisitTime,
                    visit_end_time = subscription.VisitEndTime, daily_rate = subscription.DailyRate,
                    product_details = subscription.ProductDetails, CoveringForName = user.UserName
                };
            IEnumerable<dynamic> delegatedSubs = await delegatedJobs.ToListAsync();

            subs.AddRange(delegatedSubs.Where(s => IsScheduledForDate((string)(s.schedule ?? ""), today) || acceptedExtraIds.Contains((int)s.subscription_id)));

            var result = new List<dynamic>();

            // Step 2: In a loop, look up resident name and attendance status
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                var lateVisit = lateVisits.GetValueOrDefault(subId);
                if (lateVisit is { Status: not "ACTIVE" }) continue;

                int resId = (int)sub.resident_id;
                int srvId = (int)sub.service_id;
                string? coveringFor = null;
                try { coveringFor = (string?)sub.CoveringForName; } catch {}

                var residentLeave = (dynamic?)await _context.OutOfStationPeriods
                    .Where(row => row.UserId == resId && row.UserRole == "RESIDENT" && row.Status == "ACTIVE" && (row.SubscriptionId == null || row.SubscriptionId == subId) && (today >= row.StartDate && today <= row.EndDate))
                    .OrderByDescending(row => (row.SubscriptionId != null))
                    .ThenByDescending(row => row.OosId)
                    .Select(row => new { action = row.Action, alternate_user_id = row.AlternateUserId })
                    .FirstOrDefaultAsync();
                if (residentLeave is not null && (string)residentLeave.action == "PAUSE")
                {
                    continue;
                }
                int? neighbourId = residentLeave == null ? null : (int?)residentLeave.alternate_user_id;
                int destinationUserId = neighbourId ?? resId;

                var resident = (dynamic?)await (from u in _context.Users
                from a in _context.Addresses.Where(a => a.UserId == u.UserId).DefaultIfEmpty()
                where u.UserId == destinationUserId
                orderby a.AddressId descending
                select new
                    {
                        user_name = u.UserName,
                        contact_no = u.ContactNo,
                        latitude = (decimal?)a.Latitude,
                        longitude = (decimal?)a.Longitude,
                        AddressLine = (a.AddressLine ?? a.Area)
                    })
                    .FirstOrDefaultAsync();

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                var att = (dynamic?)await _context.AttendanceRecords
                    .Where(row => row.SubscriptionId == subId && row.AttendanceDate == today)
                    .Select(row => new
                    {
                        attendance_id = row.AttendanceId,
                        subscription_id = row.SubscriptionId,
                        attendance_date = row.AttendanceDate,
                        status = row.Status,
                        visit_status = row.VisitStatus,
                        marked_by = row.MarkedBy,
                        marked_at = row.MarkedAt,
                        is_skipped = row.IsSkipped,
                        quantity = row.Quantity,
                        requested_quantity = row.RequestedQuantity,
                        requested_is_skipped = row.RequestedIsSkipped,
                        requested_notes = row.RequestedNotes,
                        requested_at = row.RequestedAt,
                        notes = row.Notes,
                        instructions = row.Instructions,
                        updated_at = row.UpdatedAt
                    })
                    .FirstOrDefaultAsync();

                int attSkipped = 0;
                decimal attQty = 1.0m;
                int reqSkipped = 0;
                decimal? reqQty = null;
                if (att != null)
                {
                    try { if (att.is_skipped != null)
                    {
                        attSkipped = Convert.ToInt32(att.is_skipped);
                    } } catch {}
                    try { if (att.quantity != null)
                    {
                        attQty = Convert.ToDecimal(att.quantity);
                    } } catch {}
                    try { if (att.requested_is_skipped != null)
                    {
                        reqSkipped = Convert.ToInt32(att.requested_is_skipped);
                    } } catch {}
                    try { if (att.requested_quantity != null)
                    {
                        reqQty = Convert.ToDecimal(att.requested_quantity);
                    } } catch {}
                }

                result.Add(new
                {
                    SubscriptionId = subId,
                    ResidentId = resId,
                    ResidentName = resident != null ? (string)resident.user_name : "Resident",
                    ResidentContact = resident == null ? "" : (string?)resident.contact_no ?? "",
                    ResidentAddress = resident == null ? null : (string?)resident.AddressLine,
                    ResidentLatitude = resident == null ? null : (decimal?)resident.latitude,
                    ResidentLongitude = resident == null ? null : (decimal?)resident.longitude,
                    IsNeighbourDelivery = neighbourId.HasValue,
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = lateVisit?.LateVisitFrom?.ToString(@"hh\:mm") ?? (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = lateVisit?.LateVisitTo?.ToString(@"hh\:mm") ?? (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    AttendanceId = att != null ? (int?)att.attendance_id : null,
                    HasRecord = att != null ? 1 : 0,
                    VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                    AttendanceStatus = att != null ? (string)att.status : "PENDING",
                    IsSkipped = attSkipped,
                    Quantity = attQty,
                    RequestedQuantity = reqQty,
                    RequestedIsSkipped = reqSkipped,
                    RequestedNotes = att != null ? (string?)att.requested_notes : null,
                    Notes = att != null ? (string?)att.notes : null,
                    Instructions = att != null ? (string?)att.instructions : null,
                    MarkedBy = att != null ? (string?)att.marked_by : null,
                    AttendanceDate = today,
                    IsProviderDelegated = coveringFor != null ? 1 : 0,
                    DelegatedFromProviderName = coveringFor
                });
            }

            return result;
        }

        // 📌 WHAT THIS FUNCTION DOES: Gets daily service schedule or history for a resident.
        //    - residentId: The resident's User ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of services taken or to be taken on this date with status and quantity.
        // Resident ki selected date ki deliveries aur visit status parhta hai.
        // Endpoint: Backend helper.
        private async Task<IEnumerable<dynamic>> GetJobsForResident(int residentId, DateTime? date = null)
        {
            if (date == null || date.Value.Date <= _clock.Today)
            {
                await ProcessAttendanceTimeouts();
            }
            DateTime targetDate = date?.Date ?? _clock.Today;
            var acceptedExtraIds = await GetAcceptedExtraServiceSubscriptionIds(targetDate);
            var lateVisits = await LoadLateVisitsOn(targetDate);
            var result = new List<dynamic>();

            // Step 1: Get active subscriptions for this resident scheduled for target date (respecting start date)
            var subs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ResidentId == residentId && row.Status == "ACTIVE" && row.StartDate <= targetDate)
                .OrderBy(row => row.VisitTime)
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
                .ToListAsync()).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate) || acceptedExtraIds.Contains((int)s.subscription_id)).ToList();

            // Step 2: Loop to look up provider name, email, contact, image, and attendance
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                var lateVisit = lateVisits.GetValueOrDefault(subId);
                if (lateVisit is { Status: not "ACTIVE" }) continue;

                int provId = (int)sub.provider_id;
                int srvId = (int)sub.service_id;

                var provUser = (dynamic?)await (from sp in _context.ServiceProviders
                join u in _context.Users on sp.UserId equals u.UserId
                where sp.ProviderId == provId
                select new { user_name = u.UserName, user_email = u.UserEmail, contact_no = u.ContactNo, user_image = u.UserImage })
                    .FirstOrDefaultAsync();

                // Check for provider leave. Leave for this subscription comes before leave for all subscriptions.
                var provOos = (dynamic?)await (from oos in _context.OutOfStationPeriods
                join provider in _context.ServiceProviders on oos.UserId equals provider.UserId
                from alt in _context.Alternates.Where(alt => oos.AlternateId == alt.AlternateId).DefaultIfEmpty()
                where provider.ProviderId == provId && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && (targetDate >= oos.StartDate && targetDate <= oos.EndDate)
                orderby oos.SubscriptionId descending
                select new { OosAction = oos.Action, AlternateName = alt.Name, AlternatePhone = alt.Phone })
                    .FirstOrDefaultAsync();

                string? provOosAction = null;
                string? provAltName = null;
                if (provOos != null)
                {
                    try { provOosAction = (string?)provOos.OosAction; } catch {}
                    try { provAltName = (string?)provOos.AlternateName; } catch {}
                }

                string providerDisplayName = provUser != null ? (string)provUser.user_name : "Provider";
                if (provOosAction == "ALTERNATE" && !string.IsNullOrEmpty(provAltName))
                {
                    string baseName = provUser != null ? (string)provUser.user_name : "Provider";
                    providerDisplayName = $"{provAltName} (Covering for {baseName})";
                }

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                var att = (dynamic?)await _context.AttendanceRecords
                    .Where(row => row.SubscriptionId == subId && row.AttendanceDate == targetDate)
                    .Select(row => new
                    {
                        attendance_id = row.AttendanceId,
                        subscription_id = row.SubscriptionId,
                        attendance_date = row.AttendanceDate,
                        status = row.Status,
                        visit_status = row.VisitStatus,
                        marked_by = row.MarkedBy,
                        marked_at = row.MarkedAt,
                        is_skipped = row.IsSkipped,
                        quantity = row.Quantity,
                        requested_quantity = row.RequestedQuantity,
                        requested_is_skipped = row.RequestedIsSkipped,
                        requested_notes = row.RequestedNotes,
                        requested_at = row.RequestedAt,
                        notes = row.Notes,
                        instructions = row.Instructions,
                        updated_at = row.UpdatedAt
                    })
                    .FirstOrDefaultAsync();

                int attSkipped = 0;
                decimal attQty = 1.0m;
                int reqSkipped = 0;
                decimal? reqQty = null;
                if (att != null)
                {
                    try { if (att.is_skipped != null)
                    {
                        attSkipped = Convert.ToInt32(att.is_skipped);
                    } } catch {}
                    try { if (att.quantity != null)
                    {
                        attQty = Convert.ToDecimal(att.quantity);
                    } } catch {}
                    try { if (att.requested_is_skipped != null)
                    {
                        reqSkipped = Convert.ToInt32(att.requested_is_skipped);
                    } } catch {}
                    try { if (att.requested_quantity != null)
                    {
                        reqQty = Convert.ToDecimal(att.requested_quantity);
                    } } catch {}
                }

                result.Add(new
                {
                    SubscriptionId = subId,
                    ProviderId = provId,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProviderName = providerDisplayName,
                    ProviderEmail = provUser != null ? (string)provUser.user_email : "",
                    ProviderContact = provUser != null ? (string)provUser.contact_no : "",
                    ProviderImage = provUser != null ? (string)provUser.user_image : null,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = lateVisit?.LateVisitFrom?.ToString(@"hh\:mm") ?? (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = lateVisit?.LateVisitTo?.ToString(@"hh\:mm") ?? (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    DailyRate = (decimal)sub.daily_rate,
                    AttendanceId = att != null ? (int?)att.attendance_id : null,
                    HasRecord = att != null ? 1 : 0,
                    VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                    AttendanceStatus = att != null ? (string)att.status : "PENDING",
                    IsSkipped = attSkipped,
                    Quantity = attQty,
                    RequestedQuantity = reqQty,
                    RequestedIsSkipped = reqSkipped,
                    RequestedNotes = att != null ? (string?)att.requested_notes : null,
                    Notes = att != null ? (string?)att.notes : null,
                    Instructions = att != null ? (string?)att.instructions : null,
                    MarkedBy = att != null ? (string?)att.marked_by : null,
                    AttendanceDate = targetDate,
                    IsDelegated = 0,
                    DelegatedFromResidentName = (string?)null,
                    IsProviderDelegated = provOosAction == "ALTERNATE" ? 1 : 0,
                    DelegatedFromProviderName = provOosAction == "ALTERNATE" ? (provUser != null ? (string?)provUser.user_name : null) : null
                });
            }

            // Step 3: Check for delegated neighbor deliveries (scoped by subscription_id when set)
            var activeDelegations = ((IEnumerable<dynamic>)await (from oos in _context.OutOfStationPeriods
            join u in _context.Users on oos.UserId equals u.UserId
            where oos.UserRole == "RESIDENT" && oos.Action == "ALTERNATE" && oos.Status == "ACTIVE" && (targetDate >= oos.StartDate && targetDate <= oos.EndDate) && oos.AlternateUserId == residentId
            select new { OriginalResidentUserId = oos.UserId, DelegatedSubscriptionId = oos.SubscriptionId, OriginalResidentName = u.UserName })
                .ToListAsync()).ToList();
            var addedDelegatedSubIds = new HashSet<int>();

            foreach (var del in activeDelegations)
            {
                int origUserId = (int)del.OriginalResidentUserId;
                int? delSubId = del.DelegatedSubscriptionId != null ? (int?)del.DelegatedSubscriptionId : null;
                string origName = (string)del.OriginalResidentName;

                var neighborSubs = ((IEnumerable<dynamic>)await _context.Subscriptions
                    .Where(row => row.ResidentId == origUserId && row.Status == "ACTIVE" && (delSubId == null || row.SubscriptionId == delSubId))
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
                    .ToListAsync()).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate) || acceptedExtraIds.Contains((int)s.subscription_id)).ToList();

                foreach (var nSub in neighborSubs)
                {
                    int nSubId = (int)nSub.subscription_id;
                    if (!addedDelegatedSubIds.Add(nSubId))
                    {
                        continue;
                    }
                    int nProvId = (int)nSub.provider_id;
                    int nSrvId = (int)nSub.service_id;

                    var provUser = (dynamic?)await (from sp in _context.ServiceProviders
                    join u in _context.Users on sp.UserId equals u.UserId
                    where sp.ProviderId == nProvId
                    select new { user_name = u.UserName, user_email = u.UserEmail, contact_no = u.ContactNo, user_image = u.UserImage })
                        .FirstOrDefaultAsync();

                    string serviceName = await _context.Services
                        .Where(row => row.ServiceId == nSrvId)
                        .Select(row => row.Service)
                        .FirstOrDefaultAsync() ?? "Service";

                    var att = (dynamic?)await _context.AttendanceRecords
                        .Where(row => row.SubscriptionId == nSubId && row.AttendanceDate == targetDate)
                        .Select(row => new
                        {
                            attendance_id = row.AttendanceId,
                            subscription_id = row.SubscriptionId,
                            attendance_date = row.AttendanceDate,
                            status = row.Status,
                            visit_status = row.VisitStatus,
                            marked_by = row.MarkedBy,
                            marked_at = row.MarkedAt,
                            is_skipped = row.IsSkipped,
                            quantity = row.Quantity,
                            requested_quantity = row.RequestedQuantity,
                            requested_is_skipped = row.RequestedIsSkipped,
                            requested_notes = row.RequestedNotes,
                            requested_at = row.RequestedAt,
                            notes = row.Notes,
                            instructions = row.Instructions,
                            updated_at = row.UpdatedAt
                        })
                        .FirstOrDefaultAsync();

                    int attSkipped = 0;
                    decimal attQty = 1.0m;
                    int reqSkipped = 0;
                    decimal? reqQty = null;
                    if (att != null)
                    {
                        try { if (att.is_skipped != null)
                        {
                            attSkipped = Convert.ToInt32(att.is_skipped);
                        } } catch {}
                        try { if (att.quantity != null)
                        {
                            attQty = Convert.ToDecimal(att.quantity);
                        } } catch {}
                        try { if (att.requested_is_skipped != null)
                        {
                            reqSkipped = Convert.ToInt32(att.requested_is_skipped);
                        } } catch {}
                        try { if (att.requested_quantity != null)
                        {
                            reqQty = Convert.ToDecimal(att.requested_quantity);
                        } } catch {}
                    }

                    result.Add(new
                    {
                        SubscriptionId = nSubId,
                        ProviderId = nProvId,
                        ServiceId = nSrvId,
                        ServiceName = serviceName,
                        ProviderName = provUser != null ? (string)provUser.user_name : "Provider",
                        ProviderEmail = provUser != null ? (string)provUser.user_email : "",
                        ProviderContact = provUser != null ? (string)provUser.contact_no : "",
                        ProviderImage = provUser != null ? (string)provUser.user_image : null,
                        ProductDetails = (string)(nSub.product_details ?? "Daily Service"),
                        VisitTime = (string)(nSub.visit_time?.ToString() ?? "07:00 AM"),
                        VisitEndTime = (string)(nSub.visit_end_time?.ToString() ?? "08:00 AM"),
                        DailyRate = (decimal)nSub.daily_rate,
                        AttendanceId = att != null ? (int?)att.attendance_id : null,
                        HasRecord = att != null ? 1 : 0,
                        VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                        AttendanceStatus = att != null ? (string)att.status : "PENDING",
                        IsSkipped = attSkipped,
                        Quantity = attQty,
                        RequestedQuantity = reqQty,
                        RequestedIsSkipped = reqSkipped,
                        RequestedNotes = att != null ? (string?)att.requested_notes : null,
                        Notes = att != null ? (string?)att.notes : null,
                        Instructions = att != null ? (string?)att.instructions : null,
                        MarkedBy = att != null ? (string?)att.marked_by : null,
                        AttendanceDate = targetDate,
                        IsDelegated = 1,
                        DelegatedFromResidentName = origName
                    });
                }
            }

            return result;
        }

        private async Task<Dictionary<int, OutOfStation>> LoadLateVisitsOn(DateTime date)
        {
            var visits = await _context.LateVisits.AsNoTracking()
                .Where(period => period.StartDate == date && period.SubscriptionId.HasValue)
                .OrderByDescending(period => period.OosId).ToListAsync();
            return visits.GroupBy(period => period.SubscriptionId!.Value)
                .ToDictionary(group => group.Key, group => group.First());
        }
    }
}
