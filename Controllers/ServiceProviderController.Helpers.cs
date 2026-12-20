// BACKEND DATA ACCESS: ServiceProviderController.Helpers.cs, ServiceProviderController.Discovery.cs, CatalogController.cs

// Provider matching mein istemal honay wale schedule aur distance ke helpers.

using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class ServiceProviderController
    {
        // Helper 1: Calculate distance between two GPS points in Kilometers
        // Do locations ka fasla kilometers mein nikalta hai.
        // Endpoint: Backend helper.
        internal static double CalculateDistanceKm(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            double rlat1 = Math.PI * (double)lat1 / 180.0;
            double rlat2 = Math.PI * (double)lat2 / 180.0;
            double theta = (double)(lon1 - lon2);
            double rtheta = Math.PI * theta / 180.0;

            double dist = Math.Sin(rlat1) * Math.Sin(rlat2) + Math.Cos(rlat1) * Math.Cos(rlat2) * Math.Cos(rtheta);
            if (dist > 1.0)
            {
                dist = 1.0;
            }
            dist = Math.Acos(dist);
            dist = dist * 180.0 / Math.PI;
            dist = dist * 60 * 1.1515 * 1.609344;
            return Math.Round(dist, 2);
        }

        // Time text parh kar TimeSpan banata hai.
        // Endpoint: Backend helper.
        internal static bool TryParseTime(string input, out TimeSpan time)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                time = TimeSpan.Zero;
                return false;
            }
            if (TimeSpan.TryParse(input, out time))
            {
                return true;
            }
            if (DateTime.TryParse(input, out DateTime dt))
            {
                time = dt.TimeOfDay;
                return true;
            }
            time = TimeSpan.Zero;
            return false;
        }

        // Check karta hai ke do time slots overlap karte hain.
        // Endpoint: Backend helper.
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

        // Check karta hai ke provider ki shift selected day par hai.
        // Endpoint: Backend helper.
        internal static bool ShiftMatchesDay(string shiftDays, string requestedDay)
        {
            return DayMatches(shiftDays, requestedDay);
        }

        // Do weekday names ko compare karta hai.
        // Endpoint: Backend helper.
        internal static bool DayMatches(string scheduleDays, string requestedDay)
        {
            if (string.IsNullOrWhiteSpace(scheduleDays) || string.IsNullOrWhiteSpace(requestedDay))
            {
                return false;
            }

            string s = scheduleDays.Trim().ToLowerInvariant();
            string r = requestedDay.Trim().ToLowerInvariant();

            if (s.Contains("daily") || s.Contains("everyday") || s.Contains("all"))
            {
                return true;
            }

            string rPrefix = r.Length >= 3 ? r.Substring(0, 3) : r;
            if (s == r || s.Contains(rPrefix))
            {
                return true;
            }

            if (s.Contains("weekday") && (rPrefix != "sat" && rPrefix != "sun"))
            {
                return true;
            }
            if (s.Contains("weekend") && (rPrefix == "sat" || rPrefix == "sun"))
            {
                return true;
            }

            var tokens = s.Split(new[] { ',', ';', ' ', '/', '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var token in tokens)
            {
                string t = token.Trim();
                string tPrefix = t.Length >= 3 ? t.Substring(0, 3) : t;
                if (t == r || tPrefix == rPrefix)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
