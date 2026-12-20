// =====================================================
// FILE: ServiceProviderController.Helpers.cs
// PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
// SCREEN / FEATURE: Provider search
// PARENT / CALLER: ServiceProviderController.cs, CatalogController.cs, Program.cs dependency injection
// RELATED FRONTEND: RequestService.jsx, ProviderPicker.jsx, residentService.js
// BACKEND CONTROLLER: ServiceProviderController.cs, CatalogController.cs
// BACKEND DATA ACCESS: ServiceProviderController.Helpers.cs, ServiceProviderController.Discovery.cs, CatalogController.cs
// DATABASE TABLES: Address, ServiceProvider, Service, User, Subscription, ServiceRequest, OutOfStation, Shift, ProviderPrice, Product
// API ENDPOINTS: POST /api/serviceprovider/find-provider, POST /api/residents/find-provider, POST /api/serviceprovider/search, GET /api/serviceprovider/find-provider, GET /api/residents/find-provider, GET /api/catalog/providers/{id}/prices, GET /api/catalog/providers/{providerId}/prices
// FUNCTIONALITIES: CalculateDistanceKm, TryParseTime, Overlaps, ShiftMatchesDay, DayMatches
// COMMON CHANGES: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.

// Provider matching mein istemal honay wale schedule aur distance ke helpers.

// 🎓 BEGINNER GUIDE — SERVICE PROVIDER REPOSITORY (DISTANCE & TIME SLOT HELPERS)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class ServiceProviderController
    {
        // Helper 1: Calculate distance between two GPS points in Kilometers
        // 📱 USED IN SCREEN: ServiceProviderController.Discovery Backend Logic
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (decimal lat1, decimal lon1, decimal lat2, decimal lon2) deta hai.
        // WORKING: Return type double.
        // RELATED FILES: ServiceProviderController.cs → FindProvider, ServiceProviderController.Discovery.cs → GetNearbyProviders, ServiceProviderController.Discovery.cs → FindProviders, RequestService.jsx → RequestService, RequestService.jsx → matchedVisitors, RequestService.jsx → findMatchingProviders.
        internal static double CalculateDistanceKm(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            double rlat1 = Math.PI * (double)lat1 / 180.0;
            double rlat2 = Math.PI * (double)lat2 / 180.0;
            double theta = (double)(lon1 - lon2);
            double rtheta = Math.PI * theta / 180.0;

            double dist = Math.Sin(rlat1) * Math.Sin(rlat2) + Math.Cos(rlat1) * Math.Cos(rlat2) * Math.Cos(rtheta);
            if (dist > 1.0) dist = 1.0;
            dist = Math.Acos(dist);
            dist = dist * 180.0 / Math.PI;
            dist = dist * 60 * 1.1515 * 1.609344;
            return Math.Round(dist, 2);
        }

        // 📱 USED IN SCREEN: ServiceProviderController.Discovery Backend Logic
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (string input, out TimeSpan time) deta hai.
        // WORKING: Return type bool.
        // RELATED FILES: ServiceProviderController.cs → FindProvider, ServiceProviderController.Discovery.cs → GetNearbyProviders, ServiceProviderController.Discovery.cs → FindProviders, RequestService.jsx → RequestService, RequestService.jsx → matchedVisitors, RequestService.jsx → findMatchingProviders.
        internal static bool TryParseTime(string input, out TimeSpan time)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                time = TimeSpan.Zero;
                return false;
            }
            if (TimeSpan.TryParse(input, out time)) return true;
            if (DateTime.TryParse(input, out DateTime dt))
            {
                time = dt.TimeOfDay;
                return true;
            }
            time = TimeSpan.Zero;
            return false;
        }

        // 📱 USED IN SCREEN: ServiceProviderController.Discovery Backend Logic
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (TimeSpan shiftStart, TimeSpan shiftEnd, TimeSpan reqFrom, TimeSpan reqTo) deta hai.
        // WORKING: Return type bool.
        // RELATED FILES: ServiceProviderController.cs → FindProvider, ServiceProviderController.Discovery.cs → GetNearbyProviders, ServiceProviderController.Discovery.cs → FindProviders, RequestService.jsx → RequestService, RequestService.jsx → matchedVisitors, RequestService.jsx → findMatchingProviders.
        internal static bool Overlaps(TimeSpan shiftStart, TimeSpan shiftEnd, TimeSpan reqFrom, TimeSpan reqTo)
        {
            if (shiftEnd > shiftStart)
            {
                return shiftStart < reqTo && shiftEnd > reqFrom;
            }
            else
            {
                return reqFrom < shiftEnd || reqTo > shiftStart || reqFrom >= shiftStart;
            }
        }

        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (string shiftDays, string requestedDay) deta hai.
        // WORKING: Return type bool.
        // RELATED FILES: ServiceProviderController.Helpers.cs → DayMatches, ServiceProviderController.cs → FindProvider, ServiceProviderController.Discovery.cs → GetNearbyProviders, ServiceProviderController.Discovery.cs → FindProviders, RequestService.jsx → RequestService, RequestService.jsx → matchedVisitors.
        internal static bool ShiftMatchesDay(string shiftDays, string requestedDay)
        {
            return DayMatches(shiftDays, requestedDay);
        }

        // 📱 USED IN SCREEN: ServiceProviderController.Discovery Backend Logic
        // PURPOSE: Resident ki location, service aur requested slots se available providers milao. Price list picker ko do.
        // DATA SOURCE: Caller arguments (string scheduleDays, string requestedDay) deta hai.
        // WORKING: Return type bool.
        // RELATED FILES: ServiceProviderController.cs → FindProvider, ServiceProviderController.Discovery.cs → GetNearbyProviders, ServiceProviderController.Discovery.cs → FindProviders, RequestService.jsx → RequestService, RequestService.jsx → matchedVisitors, RequestService.jsx → findMatchingProviders.
        internal static bool DayMatches(string scheduleDays, string requestedDay)
        {
            if (string.IsNullOrWhiteSpace(scheduleDays) || string.IsNullOrWhiteSpace(requestedDay))
                return false;

            string s = scheduleDays.Trim().ToLowerInvariant();
            string r = requestedDay.Trim().ToLowerInvariant();

            if (s.Contains("daily") || s.Contains("everyday") || s.Contains("all"))
                return true;

            string rPrefix = r.Length >= 3 ? r.Substring(0, 3) : r;
            if (s == r || s.Contains(rPrefix))
                return true;

            if (s.Contains("weekday") && (rPrefix != "sat" && rPrefix != "sun"))
                return true;
            if (s.Contains("weekend") && (rPrefix == "sat" || rPrefix == "sun"))
                return true;

            var tokens = s.Split(new[] { ',', ';', ' ', '/', '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var token in tokens)
            {
                string t = token.Trim();
                string tPrefix = t.Length >= 3 ? t.Substring(0, 3) : t;
                if (t == r || tPrefix == rPrefix)
                    return true;
            }

            return false;
        }
    }
}
