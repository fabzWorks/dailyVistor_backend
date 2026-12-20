// =====================================================
// FILE: ServiceProviderController.Discovery.cs
// PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
// SCREEN / FEATURE: Provider search
// PARENT / CALLER: ServiceProviderController.cs, CatalogController.cs, Program.cs dependency injection
// RELATED FRONTEND: RequestService.jsx, ProviderPicker.jsx, residentService.js
// BACKEND CONTROLLER: ServiceProviderController.cs, CatalogController.cs
// BACKEND DATA ACCESS: ServiceProviderController.Discovery.cs, ServiceProviderController.Helpers.cs, CatalogController.cs
// DATABASE TABLES: Address, ServiceProvider, Service, User, Subscription, ServiceRequest, OutOfStation, Shift, ProviderPrice, Product
// API ENDPOINTS: POST /api/serviceprovider/find-provider, POST /api/residents/find-provider, POST /api/serviceprovider/search, GET /api/serviceprovider/find-provider, GET /api/residents/find-provider, GET /api/catalog/providers/{id}/prices, GET /api/catalog/providers/{providerId}/prices
// FUNCTIONALITIES: GetNearbyProviders, FindProviders
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Resident ke address, products, schedule aur distance ke mutabiq providers dhoondta hai.

// 🎓 BEGINNER GUIDE — REPOSITORIE: ServiceProviderController.Discovery.cs
// 📖 Role in Architecture: Runs plain, readable MySQL SQL queries using Dapper to read/save data in the FYP2 database.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class ServiceProviderController
    {
        // 📌 WHAT THIS FUNCTION DOES: Gets nearby providers within radius
        // 📥 INPUT: userId (resident ID), serviceId
        // 💾 DATABASE: Simple queries + C# Haversine distance calculation (NO giant SQL joins!)
        // 📤 OUTPUT: List of nearby providers sorted by distance
        // 📱 USED IN SCREEN: New Subscription -> Find Providers Within Radius (RequestServiceView)
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (int userId, int serviceId) deta hai. SQL data Address, ServiceProvider, Service, User se aata ya us mein jata hai.
        // RELATED FILES: ServiceProviderController.cs → GetNearby, ServiceProviderController.cs → FindProvider, ServiceProviderController.Helpers.cs → CalculateDistanceKm, ServiceProviderController.Helpers.cs → TryParseTime, ServiceProviderController.Helpers.cs → Overlaps, ServiceProviderController.Helpers.cs → ShiftMatchesDay.
        private async Task<IEnumerable<dynamic>> GetNearbyProviders(int userId, int serviceId)
        {

            // Step 1: Get resident's GPS coordinates
            var resCoord = (dynamic?)await _context.Addresses
                .Where(row => row.UserId == userId)
                .OrderByDescending(row => row.AddressId)
                .Select(row => new { latitude = row.Latitude, longitude = row.Longitude })
                .FirstOrDefaultAsync();

            if (resCoord == null) return Enumerable.Empty<dynamic>();

            decimal resLat = (decimal)resCoord.latitude;
            decimal resLon = (decimal)resCoord.longitude;

            // Step 2: Get all providers offering this service
            var providers = ((IEnumerable<dynamic>)await _context.ServiceProviders
                .Where(row => row.ServiceId == serviceId)
                .Select(row => new
                {
                    provider_id = row.ProviderId,
                    user_id = row.UserId,
                    service_id = row.ServiceId,
                    service_radius_km = row.ServiceRadiusKm,
                    rating = row.Rating
                })
                .ToListAsync()).ToList();

            string serviceName = await _context.Services
                .Where(row => row.ServiceId == serviceId)
                .Select(row => row.Service)
                .FirstOrDefaultAsync() ?? "Service";

            var nearbyList = new List<dynamic>();

            // Step 3: Loop through each provider, get address, and calculate distance in C#
            foreach (var sp in providers)
            {
                int provUserId = (int)sp.user_id;
                int provRadius = (int)sp.service_radius_km;

                // Get provider user details
                var user = (dynamic?)await _context.Users
                    .Where(row => row.UserId == provUserId)
                    .Select(row => new { user_name = row.UserName, contact_no = row.ContactNo, user_image = row.UserImage })
                    .FirstOrDefaultAsync();

                // Get provider GPS location
                var provCoord = (dynamic?)await _context.Addresses
                    .Where(row => row.UserId == provUserId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { area = row.Area, latitude = row.Latitude, longitude = row.Longitude })
                    .FirstOrDefaultAsync();

                if (provCoord == null) continue;

                decimal provLat = (decimal)provCoord.latitude;
                decimal provLon = (decimal)provCoord.longitude;
                string provArea = (string)(provCoord.area ?? "Islamabad");

                // Calculate distance using simple C# helper
                double distanceKm = CalculateDistanceKm(resLat, resLon, provLat, provLon);

                // Check if provider is within their service radius
                if (distanceKm <= provRadius)
                {
                    nearbyList.Add(new
                    {
                        ProviderId = (int)sp.provider_id,
                        UserId = provUserId,
                        UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                        UserImage = user != null ? (string)(user.user_image ?? "") : "",
                        ServiceRadiusKm = provRadius,
                        ServiceName = serviceName,
                        Latitude = provLat,
                        Longitude = provLon,
                        Area = provArea,
                        DistanceKm = distanceKm
                    });
                }
            }

            return nearbyList.OrderBy(p => (double)p.DistanceKm);
        }

        // 📌 WHAT THIS FUNCTION DOES: Finds available service providers nearby for a service.
        // 📥 INPUT: residentId, serviceType, selectedDays, fromTime, toTime, radiusKm.
        // 💾 DATABASE: Simple queries + C# filtering for distance, shifts, and 6-resident capacity.
        // 📤 OUTPUT: List of matched providers with distance, available slots, and capacity.
        // 📱 USED IN SCREEN: ServiceProviderController.Discovery Backend Logic
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (             int residentId,              string serviceType,              List<string> selectedDays,              string fromTime,              string toTime,              int radiusKm,             List<string>? selectedProducts = null,             string? startDate = null) deta hai. SQL data Address, Subscription, ServiceRequest, ServiceProvider, OutOfStation, User, Shift, ProviderPrice, Product se aata ya us mein jata hai.
        // RELATED FILES: ServiceProviderController.cs → FindProvider, ServiceProviderController.Helpers.cs → CalculateDistanceKm, ServiceProviderController.Helpers.cs → TryParseTime, ServiceProviderController.Helpers.cs → Overlaps, ServiceProviderController.Helpers.cs → ShiftMatchesDay, ServiceProviderController.Helpers.cs → DayMatches.
        private async Task<(bool residentFound, IEnumerable<dynamic> providers)> FindProviders(
            int residentId,
            string serviceType,
            List<string> selectedDays,
            string fromTime,
            string toTime,
            int radiusKm,
            List<string>? selectedProducts = null,
            string? startDate = null)
        {

            // -------------------------------------------------------------
            // STEP 1: GET RESIDENT'S GPS COORDINATES FROM DATABASE
            // -------------------------------------------------------------
            var resCoord = (dynamic?)await _context.Addresses
                .Where(row => row.UserId == residentId)
                .OrderByDescending(row => row.AddressId)
                .Select(row => new { latitude = row.Latitude, longitude = row.Longitude })
                .FirstOrDefaultAsync();

            if (resCoord == null)
            {
                return (false, Enumerable.Empty<dynamic>());
            }

            decimal resLat;
            decimal resLon;
            try
            {
                if (resCoord.latitude == null || resCoord.longitude == null)
                    return (false, Enumerable.Empty<dynamic>());
                resLat = (decimal)resCoord.latitude;
                resLon = (decimal)resCoord.longitude;
            }
            catch
            {
                return (false, Enumerable.Empty<dynamic>());
            }

            // -------------------------------------------------------------
            // STEP 2: RESOLVE SERVICE ID
            // -------------------------------------------------------------
            int targetServiceId = 1;
            string cleanType = (serviceType ?? "Milkman").Trim().ToLowerInvariant();

            if (cleanType.Contains("garbage") || cleanType.Contains("waste"))
            {
                targetServiceId = 2;
            }
            else if (cleanType.Contains("news") || cleanType.Contains("paper"))
            {
                targetServiceId = 3;
            }
            else
            {
                targetServiceId = 1; // Milkman
            }

            string targetServiceName = targetServiceId switch
            {
                1 => "Milk Delivery",
                2 => "Garbage Collection",
                3 => "Newspaper Delivery",
                _ => "Milk Delivery"
            };

            // -------------------------------------------------------------
            // STEP 3: GET EXCLUDED PROVIDER IDS (ALREADY SUBSCRIBED OR REQUESTED)
            // -------------------------------------------------------------
            var activeSubProviderIds = (await _context.Subscriptions
                .Where(row => row.ResidentId == residentId && row.ServiceId == targetServiceId && new[] { "ACTIVE", "PAUSED" }.Contains(row.Status))
                .Select(row => row.ProviderId)
                .ToListAsync()).ToHashSet();

            var pendingReqProviderIds = (await _context.ServiceRequests
                .Where(row => row.ResidentId == residentId && row.ServiceId == targetServiceId && row.Status == "PENDING")
                .Select(row => row.ProviderId)
                .ToListAsync()).ToHashSet();

            // -------------------------------------------------------------
            // STEP 4: FETCH CANDIDATE PROVIDERS OFFERING THIS SERVICE
            // -------------------------------------------------------------
            var allProviders = ((IEnumerable<dynamic>)await _context.ServiceProviders
                .Where(row => row.ServiceId == targetServiceId)
                .Select(row => new
                {
                    provider_id = row.ProviderId,
                    user_id = row.UserId,
                    service_id = row.ServiceId,
                    service_radius_km = row.ServiceRadiusKm,
                    rating = row.Rating
                })
                .ToListAsync()).ToList();

            var nearbyCandidates = new List<dynamic>();

            foreach (var sp in allProviders)
            {
                int provId = (int)sp.provider_id;
                int provUserId = (int)sp.user_id;
                int provRadius = (int)sp.service_radius_km;

                // 🚫 Filter 1: Resident cannot be their own provider
                if (provUserId == residentId) continue;

                // 🚫 Filter 2: Exclude if already subscribed
                if (activeSubProviderIds.Contains(provId)) continue;

                // 🚫 Filter 3: Exclude if pending request already sent
                if (pendingReqProviderIds.Contains(provId)) continue;

                // 🚫 Filter 4: Exclude if provider is on OutOfStation leave on requested start date or any selected delivery day
                DateTime checkDate = _clock.Today;
                if (!string.IsNullOrWhiteSpace(startDate) && DateTime.TryParse(startDate, out var parsedDate))
                {
                    checkDate = parsedDate.Date;
                }

                var deliveryDatesToCheck = new List<DateTime>();
                if (selectedDays != null && selectedDays.Any())
                {
                    for (int offset = 0; offset < 7; offset++)
                    {
                        DateTime candidateDate = checkDate.AddDays(offset);
                        string dayName = candidateDate.DayOfWeek.ToString().Substring(0, 3).ToLowerInvariant();
                        if (selectedDays.Any(sd => sd.Trim().ToLowerInvariant().StartsWith(dayName)))
                        {
                            deliveryDatesToCheck.Add(candidateDate);
                        }
                    }
                }
                if (!deliveryDatesToCheck.Any())
                {
                    deliveryDatesToCheck.Add(checkDate);
                }

                bool isProvOos = false;
                foreach (var dateToCheck in deliveryDatesToCheck)
                {
                    int oosCount = await _context.OutOfStationPeriods
                        .Where(row => row.UserId == provUserId && row.UserRole == "PROVIDER" && row.Status == "ACTIVE" && (dateToCheck >= row.StartDate && dateToCheck <= row.EndDate))
                        .CountAsync();

                    if (oosCount > 0)
                    {
                        isProvOos = true;
                        break;
                    }
                }
                if (isProvOos) continue;

                // Look up User details
                var user = (dynamic?)await _context.Users
                    .Where(row => row.UserId == provUserId)
                    .Select(row => new { user_name = row.UserName, user_email = row.UserEmail, contact_no = row.ContactNo, user_image = row.UserImage })
                    .FirstOrDefaultAsync();

                // Look up Address details
                var addr = (dynamic?)await _context.Addresses
                    .Where(row => row.UserId == provUserId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { area = row.Area, latitude = row.Latitude, longitude = row.Longitude })
                    .FirstOrDefaultAsync();

                if (addr == null) continue;

                decimal provLat;
                decimal provLon;
                string provArea = "Islamabad";
                try
                {
                    if (addr.latitude == null || addr.longitude == null)
                        continue;
                    provLat = (decimal)addr.latitude;
                    provLon = (decimal)addr.longitude;
                    if (addr.area != null) provArea = (string)addr.area;
                }
                catch
                {
                    continue;
                }

                // Compute distance in C#
                double distanceKm = CalculateDistanceKm(resLat, resLon, provLat, provLon);

                // Distance check: within requested radius and within provider's service radius
                if (distanceKm <= radiusKm && distanceKm <= provRadius)
                {
                    nearbyCandidates.Add(new Dictionary<string, object>
                    {
                        ["provider_id"] = provId,
                        ["providerId"] = provId,
                        ["user_id"] = provUserId,
                        ["userId"] = provUserId,
                        ["user_name"] = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ["userName"] = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ["user_email"] = user != null ? (string)(user.user_email ?? "") : "",
                        ["userEmail"] = user != null ? (string)(user.user_email ?? "") : "",
                        ["contact_no"] = user != null ? (string)(user.contact_no ?? "") : "",
                        ["contactNo"] = user != null ? (string)(user.contact_no ?? "") : "",
                        ["user_image"] = user != null ? (string)(user.user_image ?? "") : "",
                        ["userImage"] = user != null ? (string)(user.user_image ?? "") : "",
                        ["service_type"] = targetServiceName,
                        ["serviceType"] = targetServiceName,
                        ["service"] = targetServiceName,
                        ["service_radius_km"] = provRadius,
                        ["serviceRadiusKm"] = provRadius,
                        ["area"] = provArea,
                        ["latitude"] = provLat,
                        ["longitude"] = provLon,
                        ["distance"] = distanceKm,
                        ["distanceKm"] = distanceKm
                    });
                }
            }

            if (!nearbyCandidates.Any())
            {
                return (true, Enumerable.Empty<dynamic>());
            }

            // -------------------------------------------------------------
            // STEP 5: FETCH SHIFTS, ACTIVE SUBSCRIPTIONS & PRODUCTS FOR CANDIDATES
            // -------------------------------------------------------------
            var candidateProviderIds = nearbyCandidates.Select(c => (int)((IDictionary<string, object>)c)["provider_id"]).Distinct().ToList();

            var shifts = ((IEnumerable<dynamic>)await _context.Shifts
                .Where(row => candidateProviderIds.Contains(row.ProviderId))
                .Select(row => new
                {
                    shift_id = row.ShiftId,
                    provider_id = row.ProviderId,
                    start_time = row.StartTime,
                    end_time = row.EndTime,
                    days = row.Days,
                    day = row.Day
                })
                .ToListAsync()).ToList();

            var activeSubs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => candidateProviderIds.Contains(row.ProviderId) && row.Status == "ACTIVE")
                .Select(row => new
                {
                    subscription_id = row.SubscriptionId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    schedule = row.Schedule,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime
                })
                .ToListAsync()).ToList();

            var providerPrices = ((IEnumerable<dynamic>)await (from pp in _context.ProviderPrices
            join p in _context.Products on pp.ProductId equals p.ProductId
            where candidateProviderIds.Contains(pp.ProviderId)
            select new { provider_id = pp.ProviderId, product_id = pp.ProductId, product_name = p.ProductName, price = pp.Price })
                .ToListAsync()).ToList();

            // -------------------------------------------------------------
            // STEP 6: CHECK PRODUCT OFFERINGS, WORKING HOURS AND 6-RESIDENT CAPACITY LIMIT
            // -------------------------------------------------------------
            TryParseTime(fromTime, out TimeSpan reqFrom);
            TryParseTime(toTime, out TimeSpan reqTo);
            if (reqTo <= reqFrom)
            {
                reqTo = reqFrom.Add(TimeSpan.FromHours(1));
            }

            int startHour = reqFrom.Hours;
            int endHour = reqTo.Hours;
            if (reqTo.Minutes > 0 || reqTo.Seconds > 0) endHour++;
            if (endHour <= startHour) endHour = startHour + 1;

            var matchedProviders = new List<dynamic>();

            foreach (var candObj in nearbyCandidates)
            {
                var candidate = (IDictionary<string, object>)candObj;
                int provId = (int)candidate["provider_id"];

                // 1. Product check: Provider must offer the selected products (if any requested)
                if (selectedProducts != null && selectedProducts.Any(p => !string.IsNullOrWhiteSpace(p)))
                {
                    var provProducts = providerPrices
                        .Where(pp => (int)pp.provider_id == provId)
                        .Select(pp => (string)(pp.product_name ?? ""))
                        .ToList();

                    bool hasAllProducts = true;
                    foreach (var reqProd in selectedProducts)
                    {
                        if (string.IsNullOrWhiteSpace(reqProd)) continue;
                        string cleanReq = reqProd.Trim().ToLowerInvariant();

                        bool matched = provProducts.Any(pName =>
                        {
                            if (string.IsNullOrWhiteSpace(pName)) return false;
                            string cleanP = pName.Trim().ToLowerInvariant();
                            return cleanP == cleanReq || cleanP.Contains(cleanReq) || cleanReq.Contains(cleanP);
                        });

                        if (!matched)
                        {
                            hasAllProducts = false;
                            break;
                        }
                    }

                    if (!hasAllProducts) continue;
                }

                var provShifts = shifts.Where(s => (int)s.provider_id == provId).ToList();

                // 2. Shift check: Provider MUST have shifts configured covering the requested day(s) and time window
                if (!provShifts.Any())
                {
                    continue; // Provider has no configured shifts
                }

                if (selectedDays != null && selectedDays.Any())
                {
                    bool coversAllDays = true;
                    foreach (var reqDay in selectedDays)
                    {
                        bool dayCovered = provShifts.Any(sh =>
                        {
                            string daysStr = (string)(sh.days ?? sh.day ?? "");
                            TimeSpan sStart = (TimeSpan)sh.start_time;
                            TimeSpan sEnd = (TimeSpan)sh.end_time;

                            return ShiftMatchesDay(daysStr, reqDay) && Overlaps(sStart, sEnd, reqFrom, reqTo);
                        });

                        if (!dayCovered)
                        {
                            coversAllDays = false;
                            break;
                        }
                    }

                    if (!coversAllDays) continue;
                }
                else
                {
                    // No specific days requested: provider must have at least one shift overlapping the requested time window
                    bool anyOverlap = provShifts.Any(sh =>
                    {
                        TimeSpan sStart = (TimeSpan)sh.start_time;
                        TimeSpan sEnd = (TimeSpan)sh.end_time;
                        return Overlaps(sStart, sEnd, reqFrom, reqTo);
                    });

                    if (!anyOverlap) continue;
                }

                // 3. Capacity Check: Max 6 residents per 1-hour time slot
                var provSubs = activeSubs.Where(s => (int)s.provider_id == provId).ToList();
                bool isAtCapacity = false;
                int maxBookedInAnySlot = 0;

                var daysToCheck = (selectedDays != null && selectedDays.Any())
                    ? selectedDays
                    : new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

                foreach (var reqDay in daysToCheck)
                {
                    for (int h = startHour; h < endHour; h++)
                    {
                        TimeSpan slotStart = TimeSpan.FromHours(h);
                        TimeSpan slotEnd = TimeSpan.FromHours(h + 1);

                        int bookedCount = 0;
                        foreach (var sub in provSubs)
                        {
                            string subSched = (string)(sub.schedule ?? "");
                            if (DayMatches(subSched, reqDay))
                            {
                                TryParseTime((string)(sub.visit_time ?? ""), out TimeSpan sStart);
                                TryParseTime((string)(sub.visit_end_time ?? ""), out TimeSpan sEnd);
                                if (sEnd <= sStart) sEnd = sStart.Add(TimeSpan.FromHours(1));

                                if (Overlaps(sStart, sEnd, slotStart, slotEnd))
                                {
                                    bookedCount++;
                                }
                            }
                        }

                        if (bookedCount > maxBookedInAnySlot)
                        {
                            maxBookedInAnySlot = bookedCount;
                        }

                        if (bookedCount >= 6)
                        {
                            isAtCapacity = true;
                            break;
                        }
                    }

                    if (isAtCapacity) break;
                }

                if (isAtCapacity) continue;

                candidate["slots_available"] = Math.Max(0, 6 - maxBookedInAnySlot);
                candidate["slotsAvailable"] = Math.Max(0, 6 - maxBookedInAnySlot);
                candidate["slots_booked"] = maxBookedInAnySlot;
                candidate["slotsBooked"] = maxBookedInAnySlot;
                candidate["max_capacity"] = 6;
                candidate["maxCapacity"] = 6;

                matchedProviders.Add(candidate);
            }

            return (true, matchedProviders);
        }

        // 🛠️ HELPER FUNCTIONS (C# Math & Time parsing)

    }
}
