// Provider info aur resident ki booking ke liye provider search ke API routes.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // Endpoints for discovering providers, checking shifts & capacities, and ratings
    [ApiController]
    [Route("api/[controller]")]
    public partial class ServiceProviderController : ControllerBase
    {

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public ServiceProviderController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER

        // 📥 INPUT: userId, serviceRadiusKm, serviceId
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_CREATE
        // User ke liye service provider profile create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/serviceprovider
        public async Task<IActionResult> Create(int userId, int serviceRadiusKm, int serviceId)
        {
            try
            {
                int providerId = await InsertServiceProvider(userId, serviceRadiusKm, serviceId);
                return CreatedAtAction(nameof(GetById), new { id = providerId }, new { message = "Provider profile created", providerId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_CREATE

        // 📥 INPUT: None
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_ALL
        // Provider profiles list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/serviceprovider
        public async Task<IActionResult> GetAll()
        {
        try
        {
            var providers = await ProviderProfiles()
                .OrderBy(provider => provider.ProviderId)
                .ToListAsync();
            return Ok(providers);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_ALL

        // 📥 INPUT: id (provider_id)
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_BY_ID
        // Provider ID se profile deta hai.
        // Frontend: Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/serviceprovider/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
        try
        {
            var provider = await ProviderProfiles().FirstOrDefaultAsync(provider => provider.ProviderId == id);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(provider);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_BY_ID

        // 📥 INPUT: userId
        // SEARCH ID: PROFILE_LOAD
        // User ID se provider profile, service aur radius deta hai.
        // Frontend: Resident / Visitor Dashboard, Shared Edit Profile, Unified Signup, Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/serviceprovider/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
        try
        {
            var provider = await ProviderProfiles().FirstOrDefaultAsync(provider => provider.UserId == userId);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(provider);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_LOAD

        // 📥 INPUT: serviceId (1=Milk, 2=Garbage, 3=Newspaper)
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_BY_SERVICE_ID
        // Service ID se providers list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/serviceprovider/service/{serviceId}
        public async Task<IActionResult> GetByServiceId(int serviceId)
        {
        try
        {
            var providers = await ProviderProfiles()
                .Where(provider => provider.ServiceId == serviceId)
                .ToListAsync();
            return Ok(providers);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_BY_SERVICE_ID

        // 📥 INPUT: userId, serviceId
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_NEARBY
        // User ki location se selected service ke nearby providers dhoondta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/serviceprovider/nearby/{userId}
        public async Task<IActionResult> GetNearby(int userId, [FromQuery] int serviceId)
        {
        try
        {
            var nearbyProviders = await GetNearbyProviders(userId, serviceId);
            return Ok(nearbyProviders);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_GET_NEARBY

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_UPDATE
        // Provider ki service aur radius update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/serviceprovider/{userId}
        public async Task<IActionResult> Update(int userId, int serviceRadiusKm, int serviceId)
        {
        try
        {
            var rows = await UpdateServiceProvider(userId, serviceRadiusKm, serviceId);
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(new { message = "Provider profile updated successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_UPDATE

        //    the main-service lock when active subscriptions or co-workers exist.
        // SEARCH ID: PROFILE_SERVICE_SETTINGS
        // Provider ki service settings update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/serviceprovider/{userId}/service-settings
        public async Task<IActionResult> UpdateServiceSettings(int userId, [FromQuery] int serviceRadiusKm, [FromQuery] int? serviceId = null)
        {
        try
        {
            var (success, message, data) = await UpdateServiceSettingsServiceProvider(userId, serviceRadiusKm, serviceId);
            if (!success)
            {
                return BadRequest(new { message, data });
            }
            return Ok(new { message, data });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_SERVICE_SETTINGS

        // 📥 INPUT: id (provider_id)
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_DELETE
        // Provider profile delete karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/serviceprovider/{id}
        public async Task<IActionResult> Delete(int id)
        {
        try
        {
            var rows = await _context.ServiceProviders
                .Where(row => row.ProviderId == id)
                .ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(new { message = "Provider deleted successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_DELETE

        // 📥 INPUT: residentId, serviceType, selectedDays, fromTime, toTime, radius
        // SEARCH ID: REQUEST_SERVICE_PROVIDER_SEARCH
        // Service, location aur availability ke mutabiq matching providers search karta hai.
        // Frontend: Resident Request Service.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/serviceprovider/find-provider
        // Endpoint: POST /api/residents/find-provider
        // Endpoint: POST /api/serviceprovider/search
        // Endpoint: GET /api/serviceprovider/find-provider
        // Endpoint: GET /api/residents/find-provider
        [HttpPost("find-provider")]
        public async Task<IActionResult> FindProvider(
            [FromBody] JsonElement? rawBody,
            [FromQuery] int? residentIdQuery,
            [FromQuery] string? serviceTypeQuery,
            [FromQuery] string? fromTimeQuery,
            [FromQuery] string? toTimeQuery,
            [FromQuery] int? radiusKmQuery)
        {
            try
            {
                int residentId = residentIdQuery ?? 1;
                string serviceType = serviceTypeQuery ?? "Milkman";
                string fromTime = fromTimeQuery ?? "06:00 AM";
                string toTime = toTimeQuery ?? "09:00 AM";
                int radiusKm = radiusKmQuery ?? 10;
                List<string> selectedDays = new();
                List<string> selectedProducts = new();
                string? startDate = null;

                if (rawBody.HasValue && rawBody.Value.ValueKind == JsonValueKind.Object)
                {
                    var body = rawBody.Value;
                    residentId = ReadInt(body, "residentId", "ResidentId", fallback: residentId);
                    serviceType = ReadString(body, "serviceType", "ServiceType", fallback: serviceType);
                    fromTime = ReadString(body, "fromTime", "FromTime", fallback: fromTime);
                    toTime = ReadString(body, "toTime", "ToTime", fallback: toTime);
                    radiusKm = ReadRadius(body, fallback: radiusKm);
                    selectedDays = ReadDaysList(body);
                    selectedProducts = ReadStringList(body, "selectedProducts", "SelectedProducts");
                    startDate = ReadString(body, "startDate", "StartDate", fallback: "");
                }

                var (residentFound, providers) = await FindProviders(residentId, serviceType, selectedDays, fromTime, toTime, radiusKm, selectedProducts, startDate);
                if (!residentFound)
                {
                    return Ok(new
                    {
                        message = "No providers found for your area",
                        providers = Array.Empty<object>()
                    });
                }

                return Ok(new
                {
                    message = "Providers found successfully",
                    providers
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error: " + ex.Message });
            }
        }
        // SEARCH ID: REQUEST_SERVICE_PROVIDER_SEARCH

        // 📥 INPUT: subscriptionId, providerId, residentUserId, rating, review
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_RATE_PROVIDER
        // Subscription se linked provider rating aur review save karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/serviceprovider/rate
        public async Task<IActionResult> RateProvider([FromBody] JsonElement body)
        {
            try
            {
                int subscriptionId = ReadInt(body, "subscriptionId", fallback: 0);
                int providerId = ReadInt(body, "providerId", fallback: 0);
                int residentUserId = ReadInt(body, "residentUserId", fallback: 0);
                decimal rating = ReadDecimal(body, "rating", fallback: 5.0m);
                string? review = body.TryGetProperty("review", out var revProp) ? revProp.GetString() : null;

                decimal newAverage = await AddRating(subscriptionId, providerId, residentUserId, rating, review);
                return Ok(new { message = "Rating submitted successfully!", rating, newAverageRating = newAverage });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error submitting rating: " + ex.Message });
            }
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_RATE_PROVIDER

        // 🛠️ HELPER FUNCTIONS FOR READING JSON INPUTS SAFELY

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_INT
        // JSON se poora number parhta hai.
        // Endpoint: Backend helper.
        private static int ReadInt(JsonElement body, string name1, string name2, int fallback)
        {
            if (body.TryGetProperty(name1, out var p1))
            {
                if (p1.ValueKind == JsonValueKind.Number)
                {
                    return p1.GetInt32();
                }
                if (int.TryParse(p1.GetString(), out var v1))
                {
                    return v1;
                }
            }
            if (body.TryGetProperty(name2, out var p2))
            {
                if (p2.ValueKind == JsonValueKind.Number)
                {
                    return p2.GetInt32();
                }
                if (int.TryParse(p2.GetString(), out var v2))
                {
                    return v2;
                }
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_INT

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_INT_2
        // JSON se poora number parhta hai.
        // Endpoint: Backend helper.
        private static int ReadInt(JsonElement body, string name, int fallback)
        {
            if (body.TryGetProperty(name, out var p))
            {
                if (p.ValueKind == JsonValueKind.Number)
                {
                    return p.GetInt32();
                }
                if (int.TryParse(p.GetString(), out var v))
                {
                    return v;
                }
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_INT_2

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_DECIMAL
        // JSON se decimal number parhta hai.
        // Endpoint: Backend helper.
        private static decimal ReadDecimal(JsonElement body, string key, decimal fallback)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                {
                    return prop.GetDecimal();
                }
                if (decimal.TryParse(prop.GetString(), out var val))
                {
                    return val;
                }
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_DECIMAL

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_STRING
        // JSON se text value parhta hai.
        // Endpoint: Backend helper.
        private static string ReadString(JsonElement body, string name1, string name2, string fallback)
        {
            if (body.TryGetProperty(name1, out var p1) && p1.ValueKind == JsonValueKind.String)
            {
                return p1.GetString() ?? fallback;
            }
            if (body.TryGetProperty(name2, out var p2) && p2.ValueKind == JsonValueKind.String)
            {
                return p2.GetString() ?? fallback;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_STRING

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_RADIUS
        // Provider search ka distance radius parhta hai.
        // Endpoint: Backend helper.
        private static int ReadRadius(JsonElement body, int fallback)
        {
            if (body.TryGetProperty("radius", out var radProp) || body.TryGetProperty("Radius", out radProp))
            {
                if (radProp.ValueKind == JsonValueKind.Number)
                {
                    return radProp.GetInt32();
                }
                if (radProp.ValueKind == JsonValueKind.String)
                {
                    string str = radProp.GetString() ?? "";
                    var digits = new string(str.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var val))
                    {
                        return val;
                    }
                }
            }
            if (body.TryGetProperty("radiusKm", out var rkmProp) && rkmProp.TryGetInt32(out var rkm))
            {
                return rkm;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_RADIUS

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_DAYS_LIST
        // Request se selected delivery days parhta hai.
        // Endpoint: Backend helper.
        private static List<string> ReadDaysList(JsonElement body)
        {
            var list = new List<string>();
            if ((body.TryGetProperty("selectedDays", out var daysProp) || body.TryGetProperty("SelectedDays", out daysProp)) && daysProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var d in daysProp.EnumerateArray())
                {
                    var s = d.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        list.Add(s);
                    }
                }
            }
            return list;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_DAYS_LIST

        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_STRING_LIST
        // JSON se text values ki list parhta hai.
        // Endpoint: Backend helper.
        private static List<string> ReadStringList(JsonElement body, string prop1, string prop2)
        {
            var list = new List<string>();
            if ((body.TryGetProperty(prop1, out var p) || body.TryGetProperty(prop2, out p)) && p.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in p.EnumerateArray())
                {
                    var s = item.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        list.Add(s);
                    }
                }
            }
            return list;
        }
        // SEARCH ID: BACKEND_SERVICE_PROVIDER_CONTROLLER_SERVICE_PROVIDER_CONTROLLER_READ_STRING_LIST
        // Provider profiles ko users aur services ke saath parhta hai.
        // Endpoint: Backend helper.
        private IQueryable<ProviderSummary> ProviderProfiles()
        {
            return
                from provider in _context.ServiceProviders
                join user in _context.Users on provider.UserId equals user.UserId into users
                from user in users.DefaultIfEmpty()
                join service in _context.Services on provider.ServiceId equals service.ServiceId into services
                from service in services.DefaultIfEmpty()
                select new ProviderSummary
                {
                    ProviderId = provider.ProviderId,
                    UserId = provider.UserId,
                    UserName = user == null ? "Provider" : user.UserName ?? "",
                    UserEmail = user.UserEmail ?? "",
                    ContactNo = user.ContactNo ?? "",
                    UserImage = user.UserImage ?? "",
                    ServiceRadiusKm = provider.ServiceRadiusKm,
                    ServiceId = provider.ServiceId,
                    ServiceName = service.Service ?? "Service",
                    Rating = provider.Rating
                };
        }


        // 📌 WHAT THIS FUNCTION DOES: Creates a new service provider profile
        // 📥 INPUT: userId, serviceRadiusKm (e.g. 10), serviceId (1=Milk, 2=Garbage, 3=News)
        // User ka service provider profile save karta hai.
        // Endpoint: Backend helper.
        internal async Task<int> InsertServiceProvider(int userId, int serviceRadiusKm, int serviceId)
        {
            var profile = new ServiceProviderProfile
            {
                UserId = userId,
                ServiceId = serviceId,
                ServiceRadiusKm = serviceRadiusKm,
                Rating = 5.0m
            };
            _context.ServiceProviders.Add(profile);
            await _context.SaveChangesAsync();
            return profile.ProviderId;
        }

        // 📌 WHAT THIS FUNCTION DOES: Updates provider service radius and service category
        // 📥 INPUT: userId, serviceRadiusKm, serviceId
        // User ke provider profile ka service aur distance radius save karta hai.
        // Endpoint: Backend helper.
        internal async Task<int> UpdateServiceProvider(int userId, int serviceRadiusKm, int serviceId)
        {

            return await _context.ServiceProviders
                .Where(row => row.UserId == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.ServiceRadiusKm, serviceRadiusKm)
                    .SetProperty(row => row.ServiceId, serviceId));
        }

        // 📌 WHAT THIS FUNCTION DOES: Saves resident rating and updates provider rating
        // 📥 INPUT: subscriptionId, providerId, residentUserId, rating, review
        // Subscription se linked provider review aur rating save karta hai.
        // Endpoint: Backend helper.
        private async Task<decimal> AddRating(int subscriptionId, int providerId, int residentUserId, decimal rating, string? review)
        {

            // 1. If subscriptionId > 0, resolve provider_id and resident_id from Subscription
            if (subscriptionId > 0)
            {
                var subInfo = (dynamic?)await _context.Subscriptions
                    .Where(row => row.SubscriptionId == subscriptionId)
                    .Select(row => new { provider_id = row.ProviderId, resident_id = row.ResidentId })
                    .FirstOrDefaultAsync();
                if (subInfo != null)
                {
                    providerId = (int)subInfo.provider_id;
                    if (residentUserId == 0 && subInfo.resident_id != null)
                    {
                        residentUserId = (int)subInfo.resident_id;
                    }
                }
            }

            // 2. If providerId matches a user_id rather than provider_id, resolve it
            int actualProvId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => row.ProviderId)
                .FirstOrDefaultAsync();
            if (actualProvId <= 0)
            {
                actualProvId = await _context.ServiceProviders
                    .Where(row => row.UserId == providerId)
                    .Select(row => row.ProviderId)
                    .FirstOrDefaultAsync();
            }
            if (actualProvId > 0)
            {
                providerId = actualProvId;
            }

            // 3. Save new rating

            {
                var model = new RatingEntry
                {
                    SubscriptionId = subscriptionId,
                    ProviderId = providerId,
                    ResidentUserId = residentUserId,
                    Rating = rating,
                    Review = review
                };
                _context.Ratings.Add(model);
                await _context.SaveChangesAsync();
            }

            // 4. Recalculate average rating
            decimal average = await _context.Ratings.Where(r => r.ProviderId == providerId)
                .AverageAsync(r => (decimal?)r.Rating) ?? 0m;
            decimal newAvg = Math.Round(average, 1, MidpointRounding.AwayFromZero);
            if (newAvg <= 0)
            {
                newAvg = rating;
            }

            // 5. Update provider rating
            await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Rating, newAvg));

            return newAvg;
        }

        // 📌 WHAT THIS FUNCTION DOES: Enforces main-service lock when provider has active
        //    subscriptions or co-workers, and updates service radius (and service if unlocked).
        // Provider ki service settings save karta hai.
        // Endpoint: Backend helper.
        private async Task<(bool Success, string Message, object? Data)> UpdateServiceSettingsServiceProvider(int userId, int serviceRadiusKm, int? newServiceId)
        {
            var prov = (dynamic?)await _context.ServiceProviders
                .Where(row => row.UserId == userId)
                .Select(row => new { provider_id = row.ProviderId, service_id = row.ServiceId, service_radius_km = row.ServiceRadiusKm })
                .FirstOrDefaultAsync();
            if (prov == null)
            {
                return (false, "Service provider profile not found.", null);
            }

            int providerId = (int)prov.provider_id;
            int currentServiceId = (int)prov.service_id;

            int activeSubsCount = await _context.Subscriptions
                .Where(row => row.ProviderId == providerId && row.Status.ToUpper() == "ACTIVE")
                .CountAsync();
            int coworkersCount = await _context.Alternates
                .Where(row => row.UserId == userId)
                .CountAsync();

            bool isMainServiceLocked = activeSubsCount > 0 || coworkersCount > 0;
            if (newServiceId.HasValue && newServiceId.Value > 0 && newServiceId.Value != currentServiceId && isMainServiceLocked)
            {
                return (false,
                    $"Your main service cannot be changed because you have {activeSubsCount} active subscriptions and {coworkersCount} co-workers.",
                    new { isMainServiceLocked, activeSubsCount, coworkersCount });
            }

            int finalServiceId = (newServiceId.HasValue && newServiceId.Value > 0) ? newServiceId.Value : currentServiceId;
            int finalRadius = Math.Max(1, serviceRadiusKm);

            await _context.ServiceProviders
                .Where(row => row.UserId == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.ServiceRadiusKm, finalRadius)
                    .SetProperty(row => row.ServiceId, finalServiceId));

            return (true, "Service settings updated successfully!", new
            {
                providerId,
                serviceId = finalServiceId,
                serviceRadiusKm = finalRadius,
                isMainServiceLocked,
                activeSubsCount,
                coworkersCount
            });
        }
    }
}
