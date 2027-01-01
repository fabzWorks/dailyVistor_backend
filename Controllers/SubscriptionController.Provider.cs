// Provider ke resident aur service subscription records parhta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class SubscriptionController
    {
        // Resident ka naam aur contact details parhta hai.
        // Endpoint: Backend helper.
        private Task<UserProfile?> GetResidentContact(int userId)
        {
            return _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        }

        // User ka sab se naya address parhta hai.
        // Endpoint: Backend helper.
        private Task<Address?> GetLatestAddress(int userId)
        {
            return _context.Addresses.Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId).FirstOrDefaultAsync();
        }

        // Service ID se service ka naam parhta hai.
        // Endpoint: Backend helper.
        private Task<string?> GetServiceName(int serviceId)
        {
            return _context.Services.Where(s => s.ServiceId == serviceId)
                .Select(s => s.Service).FirstOrDefaultAsync();
        }

        // Aaj ki delivery ka attendance record parhta hai.
        // Endpoint: Backend helper.
        private Task<Attendance?> GetTodayAttendance(int subscriptionId)
        {
            return _context.AttendanceRecords.FirstOrDefaultAsync(a => a.SubscriptionId == subscriptionId
                && a.AttendanceDate == _context.Clock.Today);
        }

        // Resident ki active out-of-station entry parhta hai.
        // Endpoint: Backend helper.
        private Task<OutOfStation?> GetResidentLeave(int residentId, int subscriptionId)
        {
            DateTime today = _context.Clock.Today;
            return _context.OutOfStationPeriods
                .AsNoTracking()
                .Where(p => p.UserId == residentId && p.UserRole == "RESIDENT" && p.Status == "ACTIVE"
                    && (p.SubscriptionId == null || p.SubscriptionId == subscriptionId)
                    && today >= p.StartDate && today <= p.EndDate)
                .OrderByDescending(p => p.SubscriptionId)
                .FirstOrDefaultAsync();
        }

        // Provider ki subscriptions aur related resident details parhta hai.
        // Endpoint: Backend helper.
        private async Task<List<object>> GetByProviderSubscription(int providerId)
        {
            await _attController.ProcessAttendanceTimeouts();
            var resultList = new List<object>();

            // Provider IDs and user IDs are separate keys.

            var subs = await _context.Subscriptions
                .AsNoTracking()
                .Where(s => s.ProviderId == providerId && (s.Status == "ACTIVE"
                    || (s.Status == "PAUSED" && s.CancellationEffectiveAt != null)))
                .OrderByDescending(s => s.SubscriptionId)
                .ToListAsync();
            var ratingSummary = (await ProviderRatingHelper.GetSummariesAsync(_context))
                .GetValueOrDefault(providerId, new ProviderRatingHelper.Summary(0m, 0));

            foreach (var sub in subs)
            {
                int subId = sub.SubscriptionId;
                int resId = sub.ResidentId;
                int srvId = sub.ServiceId;
                int actualProvId = sub.ProviderId;

                // Prefer leave for this subscription over leave for all subscriptions.
                var provOos = await (from oos in _context.OutOfStationPeriods
                join provider in _context.ServiceProviders on oos.UserId equals provider.UserId
                from alt in _context.Alternates.Where(alt => oos.AlternateId == alt.AlternateId).DefaultIfEmpty()
                where provider.ProviderId == providerId && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate)
                orderby oos.SubscriptionId descending
                select new { OosAction = oos.Action, AlternateName = alt.Name, AlternatePhone = alt.Phone })
                    .FirstOrDefaultAsync();
                string? providerOosAction = provOos != null ? provOos.OosAction : null;
                string? providerAltName = provOos != null ? provOos.AlternateName : null;
                string? providerAltPhone = provOos != null ? provOos.AlternatePhone : null;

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
                Alternate? alternate = null;
                if (resOos?.AlternateId != null)
                {
                    alternate = await _context.Alternates.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.AlternateId == resOos.AlternateId);
                }

                // Look up provider rating
                decimal resLat = 33.65411671m;
                decimal resLon = 73.08904356m;
                string resArea = "Islamabad";
                if (resAddr != null)
                {
                    try
                    {
                        resLat = resAddr.Latitude;
                        resLon = resAddr.Longitude;
                        if (resAddr.Area != null)
                        {
                            resArea = resAddr.Area;
                        }
                    }
                    catch
                    {
                    }
                }

                decimal altLat = resLat;
                decimal altLon = resLon;
                string altAddress = "Neighbour House";
                if (resOos != null)
                {
                    try
                    {
                        if (alternate?.Address != null)
                        {
                            altAddress = alternate.Address;
                        }
                        if (resOos.AlternateUserId != null)
                        {
                            int altUid = resOos.AlternateUserId.Value;
                            var altAddr = await GetLatestAddress(altUid);
                            if (altAddr != null)
                            {
                                altLat = altAddr.Latitude;
                                altLon = altAddr.Longitude;
                                if (altAddr.Area != null)
                                {
                                    altAddress = altAddr.Area;
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }

                resultList.Add(new
                {
                    SubscriptionId = subId,
                    RequestId = sub.RequestId,
                    ResidentId = resId,
                    ResidentName = resUser != null ? resUser.UserName : "Resident",
                    ResidentContact = resUser != null ? resUser.ContactNo : "",
                    ResidentAddress = resArea,
                    ResidentLatitude = resLat,
                    ResidentLongitude = resLon,
                    ProviderId = actualProvId,
                    ProviderUserId = (int?)null,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProductDetails = sub.ProductDetails ?? "Daily Service",
                    Schedule = sub.Schedule ?? "Daily",
                    VisitTime = sub.VisitTime ?? "07:00 AM",
                    VisitEndTime = sub.VisitEndTime ?? "08:00 AM",
                    DailyRate = sub.DailyRate,
                    StartDate = sub.StartDate.ToString("yyyy-MM-dd"),
                    Status = sub.Status,
                    sub.CancellationEffectiveAt,
                    CreatedAt = sub.CreatedAt,
                    PendingProductDetails = sub.PendingProductDetails,
                    PendingDailyRate = sub.PendingDailyRate,
                    PlanChangeStatus = sub.PlanChangeStatus ?? "NONE",
                    PlanChangeNotes = sub.PlanChangeNotes,
                    PlanChangeRequestedAt = sub.PlanChangeRequestedAt,
                    LastPaymentDate = sub.LastPaymentDate,
                    PaymentRequestStatus = sub.PaymentRequestStatus ?? "NONE",
                    PaymentRequestedAmount = sub.PaymentRequestedAmount ?? 0.00m,
                    PaymentRequestedAt = sub.PaymentRequestedAt,
                    ProviderRating = ratingSummary.AverageRating,
                    ProviderRatingCount = ratingSummary.RatingCount,
                    IsOutOfStation = resOos != null ? 1 : 0,
                    OosAction = resOos != null ? resOos.Action : null,
                    OosStartDate = resOos?.StartDate,
                    OosEndDate = resOos?.EndDate,
                    AlternateName = alternate?.Name,
                    AlternatePhone = alternate?.Phone,
                    AlternateAddress = altAddress,
                    AlternateLatitude = altLat,
                    AlternateLongitude = altLon,
                    VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                    AttendanceStatus = todayAtt != null ? todayAtt.Status : "PENDING",
                    TodayInstructions = (string?)null,
                    AlternateUserId = resOos != null ? resOos.AlternateUserId : null,
                    IsProviderDelegated = 0,
                    DelegatedFromProviderName = (string?)null,
                    ProviderIsOutOfStation = providerOosAction != null ? 1 : 0,
                    ProviderOosAction = providerOosAction,
                    ProviderAlternateName = providerAltName,
                    ProviderAlternatePhone = providerAltPhone
                });
            }

            // STEP 2: Check if another provider delegated their deliveries to this provider
            int currentProvUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();
            if (currentProvUserId == 0)
            {
                currentProvUserId = providerId;
            }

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
                int origUserId = del.OriginalProviderUserId;
                int? delSubId = del.DelegatedSubscriptionId;
                string origName = del.OriginalProviderName;
                int? origProvId = del.OriginalProviderId;

                var origSubs = await (
                    from s in _context.Subscriptions.AsNoTracking()
                    from sp in _context.ServiceProviders.Where(sp => s.ProviderId == sp.ProviderId).DefaultIfEmpty()
                    where (s.ProviderId == origProvId || sp.UserId == origUserId) && s.Status.ToUpper() == "ACTIVE"
                        && s.StartDate <= _context.Clock.Today && (delSubId == null || s.SubscriptionId == delSubId)
                    select s)
                    .ToListAsync();

                foreach (var sub in origSubs)
                {
                    int subId = sub.SubscriptionId;
                    if (!addedDelegatedProvSubIds.Add(subId))
                    {
                        continue;
                    }
                    int resId = sub.ResidentId;
                    int srvId = sub.ServiceId;
                    int actualProvId = sub.ProviderId;

                    var resUser = await GetResidentContact(resId);

                    var resAddr = await GetLatestAddress(resId);

                    string serviceName = await GetServiceName(srvId) ?? "Service";

                    var todayAtt = await GetTodayAttendance(subId);

                    var resOos = await GetResidentLeave(resId, subId);
                    Alternate? alternate = null;
                    if (resOos?.AlternateId != null)
                    {
                        alternate = await _context.Alternates.AsNoTracking()
                            .FirstOrDefaultAsync(a => a.AlternateId == resOos.AlternateId);
                    }

                    decimal resLat = 33.65411671m;
                    decimal resLon = 73.08904356m;
                    string resArea = "Islamabad";
                    if (resAddr != null)
                    {
                        try
                        {
                            resLat = resAddr.Latitude;
                            resLon = resAddr.Longitude;
                            if (resAddr.Area != null)
                            {
                                resArea = resAddr.Area;
                            }
                        }
                        catch
                        {
                        }
                    }

                    decimal altLat = resLat;
                    decimal altLon = resLon;
                    string altAddress = "Neighbour House";
                    if (resOos != null)
                    {
                        try
                        {
                            if (alternate?.Address != null)
                            {
                                altAddress = alternate.Address;
                            }
                            if (resOos.AlternateUserId != null)
                            {
                                int altUid = resOos.AlternateUserId.Value;
                                var altAddr = await GetLatestAddress(altUid);
                                if (altAddr != null)
                                {
                                    altLat = altAddr.Latitude;
                                    altLon = altAddr.Longitude;
                                    if (altAddr.Area != null)
                                    {
                                        altAddress = altAddr.Area;
                                    }
                                }
                            }
                        }
                        catch
                        {
                        }
                    }

                    resultList.Add(new
                    {
                        SubscriptionId = subId,
                        RequestId = sub.RequestId,
                        ResidentId = resId,
                        ResidentName = resUser != null ? resUser.UserName : "Resident",
                        ResidentContact = resUser != null ? resUser.ContactNo : "",
                        ResidentAddress = resArea,
                        ResidentLatitude = resLat,
                        ResidentLongitude = resLon,
                        ProviderId = actualProvId,
                        ProviderUserId = (int?)null,
                        ServiceId = srvId,
                        ServiceName = serviceName,
                        ProductDetails = sub.ProductDetails ?? "Daily Service",
                        Schedule = sub.Schedule ?? "Daily",
                        VisitTime = sub.VisitTime ?? "07:00 AM",
                        VisitEndTime = sub.VisitEndTime ?? "08:00 AM",
                        DailyRate = sub.DailyRate,
                        StartDate = sub.StartDate.ToString("yyyy-MM-dd"),
                        Status = sub.Status,
                        CreatedAt = sub.CreatedAt,
                        PendingProductDetails = sub.PendingProductDetails,
                        PendingDailyRate = sub.PendingDailyRate,
                        PlanChangeStatus = sub.PlanChangeStatus ?? "NONE",
                        PlanChangeNotes = sub.PlanChangeNotes,
                        PlanChangeRequestedAt = sub.PlanChangeRequestedAt,
                        LastPaymentDate = sub.LastPaymentDate,
                        PaymentRequestStatus = sub.PaymentRequestStatus ?? "NONE",
                        PaymentRequestedAmount = sub.PaymentRequestedAmount ?? 0.00m,
                        PaymentRequestedAt = sub.PaymentRequestedAt,
                        ProviderRating = 4.8m,
                        IsOutOfStation = resOos != null ? 1 : 0,
                        OosAction = resOos != null ? resOos.Action : null,
                        OosStartDate = resOos?.StartDate,
                        OosEndDate = resOos?.EndDate,
                        AlternateName = alternate?.Name,
                        AlternatePhone = alternate?.Phone,
                        AlternateAddress = altAddress,
                        AlternateLatitude = altLat,
                        AlternateLongitude = altLon,
                        VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                        AttendanceStatus = todayAtt != null ? todayAtt.Status : "PENDING",
                        TodayInstructions = (string?)null,
                        AlternateUserId = resOos != null ? resOos.AlternateUserId : null,
                        IsProviderDelegated = 1,
                        DelegatedFromProviderName = origName
                    });
                }
            }

            return resultList;
        }

    }
}
