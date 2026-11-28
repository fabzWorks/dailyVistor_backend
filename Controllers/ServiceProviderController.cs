using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;
using System.Text.Json;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceProviderController : ControllerBase
    {
        private readonly ServiceProviderRepository _providerRepo;

        public ServiceProviderController(ServiceProviderRepository providerRepo)
        {
            _providerRepo = providerRepo;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int userId, int serviceRadiusKm, int serviceId)
        {
            try
            {
                int providerId = await _providerRepo.Create(userId, serviceRadiusKm, serviceId);
                return CreatedAtAction(nameof(GetById), new { id = providerId }, new { message = "Provider profile created", providerId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var providers = await _providerRepo.GetAll();
            return Ok(providers);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var provider = await _providerRepo.GetById(id);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(provider);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var provider = await _providerRepo.GetByUserId(userId);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(provider);
        }

        [HttpGet("service/{serviceId}")]
        public async Task<IActionResult> GetByServiceId(int serviceId)
        {
            var providers = await _providerRepo.GetByServiceId(serviceId);
            return Ok(providers);
        }

        [HttpGet("nearby/{userId}")]
        public async Task<IActionResult> GetNearby(int userId, [FromQuery] int serviceId)
        {
            var nearbyProviders = await _providerRepo.GetNearbyProviders(userId, serviceId);
            return Ok(nearbyProviders);
        }

        [HttpPut("{userId}")]
        public async Task<IActionResult> Update(int userId, int serviceRadiusKm, int serviceId)
        {
            dynamic? current = await _providerRepo.GetByUserId(userId);
            if (current == null)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            if (serviceId != (int)current.ServiceId)
            {
                return BadRequest(new { message = "The service of a provider can not be changed after sign-up." });
            }
            var rows = await _providerRepo.Update(userId, serviceRadiusKm, serviceId);
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(new { message = "Provider profile updated successfully" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _providerRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(new { message = "Provider deleted successfully" });
        }

        // ========================================================================
        // 📦 PRODUCTS & PRICES of a provider (used by sign-up and by Edit Profile)
        // GET /api/serviceprovider/{providerId}/products  -> every product of his service, offered true/false + price
        // PUT /api/serviceprovider/{providerId}/products  -> body { "products": [ { "productName": "Cow Milk", "price": 110 } ] }
        //     replaces his list. A provider can only sell products of HIS OWN service.
        // ========================================================================
        [HttpGet("{providerId:int}/products")]
        public async Task<IActionResult> GetProducts(int providerId)
        {
            return Ok(await _providerRepo.GetProductCatalog(providerId));
        }

        [HttpPut("{providerId:int}/products")]
        public async Task<IActionResult> SaveProducts(int providerId, [FromBody] JsonElement body)
        {
            var list = new List<(string name, decimal price)>();
            JsonElement arr = body;
            if (body.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in body.EnumerateObject())
                    if (string.Equals(p.Name, "products", StringComparison.OrdinalIgnoreCase)) arr = p.Value;
            }
            if (arr.ValueKind != JsonValueKind.Array)
            {
                return BadRequest(new { message = "Send { \"products\": [ { \"productName\": \"Cow Milk\", \"price\": 110 } ] }" });
            }
            foreach (var item in arr.EnumerateArray())
            {
                string name = "";
                decimal price = 0;
                foreach (var p in item.EnumerateObject())
                {
                    if (p.NameEquals("productName") || p.NameEquals("name")) name = p.Value.GetString() ?? "";
                    if (p.NameEquals("price"))
                    {
                        if (p.Value.ValueKind == JsonValueKind.Number) price = p.Value.GetDecimal();
                        else decimal.TryParse(p.Value.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                    }
                }
                if (!string.IsNullOrWhiteSpace(name)) list.Add((name, price));
            }
            var (saved, error) = await _providerRepo.SaveProducts(providerId, list);
            if (error != null) return BadRequest(new { message = error });
            return Ok(new { message = "Products saved", saved });
        }

        // Finds providers whose own service radius covers the resident location.
        // Returns: 200 OK with list of matching providers from MySQL database
        [HttpPost("find-provider")]
        [HttpPost("/api/residents/find-provider")]
        [HttpPost("search")]
        [HttpGet("find-provider")]
        [HttpGet("/api/residents/find-provider")]
        public async Task<IActionResult> FindProvider(
            [FromBody] JsonElement? rawBody,
            [FromQuery] int? residentIdQuery,
            [FromQuery] string? serviceTypeQuery,
            [FromQuery] string? fromTimeQuery,
            [FromQuery] string? toTimeQuery)
        {
            try
            {
                int residentId = residentIdQuery ?? 1;
                string serviceType = serviceTypeQuery ?? "Milkman";
                string fromTime = fromTimeQuery ?? "06:00 AM";
                string toTime = toTimeQuery ?? "09:00 AM";
                List<string> selectedDays = new();

                if (rawBody.HasValue && rawBody.Value.ValueKind == JsonValueKind.Object)
                {
                    var body = rawBody.Value;
                    if (body.TryGetProperty("residentId", out var rProp) || body.TryGetProperty("ResidentId", out rProp))
                    {
                        if (rProp.ValueKind == JsonValueKind.Number) residentId = rProp.GetInt32();
                        else if (int.TryParse(rProp.GetString(), out var rParsed)) residentId = rParsed;
                    }

                    if ((body.TryGetProperty("serviceType", out var stProp) || body.TryGetProperty("ServiceType", out stProp)) && stProp.ValueKind == JsonValueKind.String)
                    {
                        serviceType = stProp.GetString() ?? serviceType;
                    }

                    if ((body.TryGetProperty("fromTime", out var ftProp) || body.TryGetProperty("FromTime", out ftProp)) && ftProp.ValueKind == JsonValueKind.String)
                    {
                        fromTime = ftProp.GetString() ?? fromTime;
                    }

                    if ((body.TryGetProperty("toTime", out var ttProp) || body.TryGetProperty("ToTime", out ttProp)) && ttProp.ValueKind == JsonValueKind.String)
                    {
                        toTime = ttProp.GetString() ?? toTime;
                    }

                    if ((body.TryGetProperty("selectedDays", out var daysProp) || body.TryGetProperty("SelectedDays", out daysProp)) && daysProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var d in daysProp.EnumerateArray())
                        {
                            var s = d.GetString();
                            if (!string.IsNullOrWhiteSpace(s)) selectedDays.Add(s);
                        }
                    }
                }

                // New style: the request carries "groups" (days + time window + products per group).
                // Old style (selectedDays + fromTime + toTime) is turned into ONE group without products.
                List<RequestGroup> groups = new();
                if (rawBody.HasValue && rawBody.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var p in rawBody.Value.EnumerateObject())
                        if (string.Equals(p.Name, "groups", StringComparison.OrdinalIgnoreCase))
                            groups = ScheduleLogic.GroupsFromElement(p.Value);
                }
                if (groups.Count == 0)
                {
                    groups.Add(new RequestGroup
                    {
                        Days = selectedDays.Count > 0 ? selectedDays : ScheduleLogic.Week.ToList(),
                        From = fromTime,
                        To = toTime,
                    });
                    groups = ScheduleLogic.NormalizeGroups(groups);
                }

                var (residentFound, providers) = await _providerRepo.FindProviders(residentId, serviceType, groups);
                if (!residentFound)
                {
                    return Ok(new
                    {
                        message = "Resident location is missing. Please update your address.",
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
    }
}
