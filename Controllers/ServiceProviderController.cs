using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq.Expressions;
using System.Text.Json;

namespace fyp2.Controllers
{
    // /serviceprovider  -  providers (milkman, garbage collector...), unke products/prices, aur provider dhoondna
    [ApiController]
    [Route("api/my/serviceprovider")]
    [Route("api/serviceprovider")]
    public class ServiceProviderController : ControllerBase
    {
        private readonly AppDbContext db;

        public ServiceProviderController(AppDbContext context)
        {
            db = context;
        }

        // ------------------------------------------------------------------------------------
        // POST /serviceprovider?userId=1&serviceRadiusKm=5&serviceId=1
        // ------------------------------------------------------------------------------------
        [HttpPost]
        public IActionResult Create(int userId, int serviceRadiusKm, int serviceId)
        {
            try
            {
                var provider = new ServiceProviderEntity
                {
                    UserId = userId,
                    ServiceRadiusKm = serviceRadiusKm,
                    ServiceId = serviceId
                };

                db.ServiceProviders.Add(provider);
                db.SaveChanges();

                int providerId = provider.ProviderId;
                return CreatedAtAction(nameof(GetById), new { id = providerId }, new { message = "Provider profile created", providerId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /serviceprovider
        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                return Ok(LoadProviders(db, null));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /serviceprovider/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var provider = LoadProviders(db, sp => sp.ProviderId == id).FirstOrDefault();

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

        // GET /serviceprovider/user/1
        [HttpGet("user/{userId}")]
        public IActionResult GetByUserId(int userId)
        {
            try
            {
                var provider = LoadProviders(db, sp => sp.UserId == userId).FirstOrDefault();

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

        // GET /serviceprovider/service/1   -> ek service ke saare providers
        [HttpGet("service/{serviceId}")]
        public IActionResult GetByServiceId(int serviceId)
        {
            try
            {
                return Ok(LoadProviders(db, sp => sp.ServiceId == serviceId));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /serviceprovider/nearby/1?serviceId=1
        // Resident (userId) ke qareeb is service ke providers, jo apne radius ke andar hon.
        // ------------------------------------------------------------------------------------
        [HttpGet("nearby/{userId}")]
        public IActionResult GetNearby(int userId, [FromQuery] int serviceId)
        {
            try
            {
                var residentAddress = Helpers.LatestAddress(db, userId);

                if (residentAddress == null)
                {
                    return Ok(new List<object>());
                }

                var providers = (from sp in db.ServiceProviders
                                 join u in db.Users on sp.UserId equals u.UserId
                                 join s in db.Services on sp.ServiceId equals s.ServiceId
                                 where sp.ServiceId == serviceId
                                 select new
                                 {
                                     sp.ProviderId,
                                     sp.ServiceRadiusKm,
                                     u.UserId,
                                     u.UserName,
                                     u.ContactNo,
                                     ServiceName = s.ServiceName
                                 }).ToList();

                var addresses = Helpers.LatestAddresses(db, providers.Select(p => p.UserId).ToList());

                var list = new List<MyNearbyServiceProvider>();

                foreach (var p in providers)
                {
                    if (!addresses.TryGetValue(p.UserId, out var address))
                    {
                        continue;
                    }

                    double distance = Helpers.DistanceKm(
                        (double)residentAddress.Latitude, (double)residentAddress.Longitude,
                        (double)address.Latitude, (double)address.Longitude);

                    // provider apne radius ke andar hona chahiye
                    if (distance > p.ServiceRadiusKm)
                    {
                        continue;
                    }

                    list.Add(new MyNearbyServiceProvider
                    {
                        ProviderId = p.ProviderId,
                        UserId = p.UserId,
                        UserName = p.UserName,
                        ContactNo = p.ContactNo,
                        ServiceRadiusKm = p.ServiceRadiusKm,
                        ServiceName = p.ServiceName,
                        Latitude = address.Latitude,
                        Longitude = address.Longitude,
                        Area = address.Area,
                        DistanceKm = distance
                    });
                }

                return Ok(list.OrderBy(p => p.DistanceKm).ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // PUT /serviceprovider/1?serviceRadiusKm=5&serviceId=1   (1 = userId)
        // ------------------------------------------------------------------------------------
        [HttpPut("{userId}")]
        public IActionResult Update(int userId, int serviceRadiusKm, int serviceId)
        {
            try
            {
                var provider = db.ServiceProviders.Where(sp => sp.UserId == userId).FirstOrDefault();

                if (provider == null)
                {
                    return NotFound(new { message = $"Provider for User ID {userId} not found" });
                }

                if (serviceId != provider.ServiceId)
                {
                    return BadRequest(new { message = "The service of a provider can not be changed after sign-up." });
                }

                provider.ServiceRadiusKm = serviceRadiusKm;
                db.SaveChanges();

                return Ok(new { message = "Provider profile updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /serviceprovider/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var provider = db.ServiceProviders
                    .Where(sp => sp.ProviderId == id)
                    .FirstOrDefault();

                if (provider == null)
                {
                    return NotFound(new { message = $"Provider with ID {id} not found" });
                }

                db.ServiceProviders.Remove(provider);
                db.SaveChanges();

                return Ok(new { message = "Provider deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /serviceprovider/1/products
        // Provider ki service ke saare products. Offered = 1 agar usne price rakhi hai.
        // ------------------------------------------------------------------------------------
        [HttpGet("{providerId:int}/products")]
        public IActionResult GetProducts(int providerId)
        {
            try
            {
                var provider = db.ServiceProviders
                    .Where(sp => sp.ProviderId == providerId)
                    .Select(sp => new { sp.ServiceId })
                    .FirstOrDefault();

                if (provider == null)
                {
                    return Ok(new List<object>());
                }

                // Product + ProviderPrice (LEFT JOIN: price ho ya na ho)
                var list = (from p in db.Products
                            where p.ServiceId == provider.ServiceId
                            join pp in db.ProviderPrices.Where(x => x.ProviderId == providerId)
                                on p.ProductId equals pp.ProductId into priceGroup
                            from pp in priceGroup.DefaultIfEmpty()
                            orderby p.ProductId
                            select new
                            {
                                ProductId = p.ProductId,
                                ProductName = p.ProductName,
                                Unit = p.Unit,
                                Language = p.Language,
                                Offered = pp == null ? 0 : 1,
                                Price = pp == null ? (decimal?)null : pp.Price
                            }).ToList();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // PUT /serviceprovider/1/products
        // body: { "products": [ { "productName": "Cow Milk", "price": 110 } ] }
        // Jo products list mein hain unki price save, baqi (is provider ki service ke) hata diye.
        // ------------------------------------------------------------------------------------
        [HttpPut("{providerId:int}/products")]
        public IActionResult SaveProducts(int providerId, [FromBody] JsonElement body)
        {
            // 1. JSON se (naam, price) ki list nikalo
            var requested = new List<(string name, decimal price)>();

            JsonElement array = body;
            if (body.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in body.EnumerateObject())
                {
                    if (string.Equals(p.Name, "products", StringComparison.OrdinalIgnoreCase))
                    {
                        array = p.Value;
                    }
                }
            }

            if (array.ValueKind != JsonValueKind.Array)
            {
                return BadRequest(new { message = "Send { \"products\": [ { \"productName\": \"Cow Milk\", \"price\": 110 } ] }" });
            }

            foreach (var item in array.EnumerateArray())
            {
                string name = "";
                decimal price = 0;

                foreach (var p in item.EnumerateObject())
                {
                    if (p.NameEquals("productName") || p.NameEquals("name"))
                    {
                        name = p.Value.GetString() ?? "";
                    }

                    if (p.NameEquals("price"))
                    {
                        if (p.Value.ValueKind == JsonValueKind.Number)
                        {
                            price = p.Value.GetDecimal();
                        }
                        else
                        {
                            decimal.TryParse(p.Value.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    requested.Add((name, price));
                }
            }

            try
            {
                // 2. Provider ki service ke products (sirf inhi ki price rakhi ja sakti hai)
                int? providerServiceId = db.ServiceProviders
                    .Where(sp => sp.ProviderId == providerId)
                    .Select(sp => (int?)sp.ServiceId)
                    .FirstOrDefault();

                // provider na mile to providerServiceId null hota hai aur allowed khali rehti hai
                var allowed = db.Products
                    .Where(p => providerServiceId != null && p.ServiceId == providerServiceId)
                    .Select(p => new
                    {
                        p.ProductId,
                        p.ProductName
                    })
                    .ToList();

                if (allowed.Count == 0)
                {
                    return BadRequest(new { message = "Provider not found." });
                }

                // 3. Har naam ko asli product se milao
                var chosen = new Dictionary<int, decimal>();   // productId -> price

                foreach (var (name, price) in requested)
                {
                    string key = ScheduleLogic.NormalizeProduct(name);
                    var hit = allowed.FirstOrDefault(a => ScheduleLogic.NormalizeProduct(a.ProductName) == key);

                    if (hit == null)
                    {
                        return BadRequest(new { message = $"'{name}' is not a product of your service." });
                    }

                    if (price < 0)
                    {
                        return BadRequest(new { message = $"Price of '{name}' can not be negative." });
                    }

                    chosen[hit.ProductId] = price;
                }

                // 4. Database mein: chuni hui ki price badlo/banao, baqi hata do (ek saath save)
                var allowedIds = allowed.Select(a => a.ProductId).ToList();

                var existing = db.ProviderPrices
                    .Where(pp => pp.ProviderId == providerId && allowedIds.Contains(pp.ProductId))
                    .ToList();

                foreach (var row in existing)
                {
                    if (chosen.TryGetValue(row.ProductId, out decimal newPrice))
                    {
                        row.Price = newPrice;
                    }
                    else
                    {
                        db.ProviderPrices.Remove(row);
                    }
                }

                foreach (var pair in chosen)
                {
                    if (!existing.Any(r => r.ProductId == pair.Key))
                    {
                        db.ProviderPrices.Add(new ProviderPriceEntity
                        {
                            ProviderId = providerId,
                            ProductId = pair.Key,
                            Price = pair.Value
                        });
                    }
                }

                db.SaveChanges();

                return Ok(new { message = "Products saved", saved = chosen.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /api/my/serviceprovider/1/summary
        // Provider ka dashboard summary (clients, requests, aaj ki deliveries, kamayi)
        // ------------------------------------------------------------------------------------
        [HttpGet("{providerId:int}/summary")]
        public IActionResult GetSummary(int providerId)
        {
            try
            {
                var today = DateTime.Today;
                string month = today.ToString("yyyy-MM");

                var summary = db.ServiceProviders
                    .Where(sp => sp.ProviderId == providerId)
                    .Select(sp => new
                    {
                        sp.ProviderId,
                        sp.UserId,
                        sp.Rating,

                        ProviderName = db.Users
                            .Where(u => u.UserId == sp.UserId)
                            .Select(u => u.UserName)
                            .FirstOrDefault(),

                        ActiveClients = db.Subscriptions
                            .Count(s => s.ProviderId == sp.ProviderId && s.Status == "ACTIVE"),

                        PendingRequests = db.ServiceRequests
                            .Count(r => r.ProviderId == sp.ProviderId && r.Status == "PENDING"),

                        TodayDeliveries = db.Attendances
                            .Count(a => a.AttendanceDate == today
                                && db.Subscriptions.Any(s => s.SubscriptionId == a.SubscriptionId && s.ProviderId == sp.ProviderId)),

                        TodayCompleted = db.Attendances
                            .Count(a => a.AttendanceDate == today && a.VisitStatus == "COMPLETED"
                                && db.Subscriptions.Any(s => s.SubscriptionId == a.SubscriptionId && s.ProviderId == sp.ProviderId)),

                        MonthEarnings = db.Payments
                            .Where(p => p.BillingMonth == month && p.Status == "PAID"
                                && db.Subscriptions.Any(s => s.SubscriptionId == p.SubscriptionId && s.ProviderId == sp.ProviderId))
                            .Sum(p => (decimal?)p.TotalAmount) ?? 0,

                        PendingPayments = db.Payments
                            .Count(p => p.BillingMonth == month && p.Status == "PENDING"
                                && db.Subscriptions.Any(s => s.SubscriptionId == p.SubscriptionId && s.ProviderId == sp.ProviderId))
                    })
                    .FirstOrDefault();

                if (summary == null)
                {
                    return NotFound(new { message = "Provider not found" });
                }

                return Ok(summary);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // POST /serviceprovider/find-provider   (aur /residents/find-provider, /search)
        // Resident ke liye munasib providers: service, doori, shift, products ki price aur capacity ke hisaab se.
        //
        // NOTE: In [Http...] attributes ke neeche seedha FindProvider method hona chahiye.
        // Beech mein koi doosra method na rakhein, warna ye routes us method par lag jayenge.
        // ------------------------------------------------------------------------------------
        [HttpPost("find-provider")]
        [HttpPost("/api/my/residents/find-provider")]
        [HttpPost("/api/residents/find-provider")]
        [HttpPost("search")]
        [HttpGet("find-provider")]
        [HttpGet("/api/my/residents/find-provider")]
        [HttpGet("/api/residents/find-provider")]
        public IActionResult FindProvider(
            [FromBody] JsonElement? rawBody,
            [FromQuery] int? residentIdQuery,
            [FromQuery] string? serviceTypeQuery,
            [FromQuery] string? fromTimeQuery,
            [FromQuery] string? toTimeQuery)
        {
            try
            {
                // Default values (agar frontend ne kuch na bheja ho)
                int residentId = residentIdQuery ?? 1;
                string serviceType = serviceTypeQuery ?? "Milkman";
                string fromTime = fromTimeQuery ?? "06:00 AM";
                string toTime = toTimeQuery ?? "09:00 AM";
                List<string> selectedDays = new();

                // JSON body se values uthao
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

                // Naya format: "groups" (alag alag din ke alag products). Na ho to purana ek-group wala.
                List<RequestGroup> groups = new();

                if (rawBody.HasValue && rawBody.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var p in rawBody.Value.EnumerateObject())
                    {
                        if (string.Equals(p.Name, "groups", StringComparison.OrdinalIgnoreCase))
                        {
                            groups = ScheduleLogic.GroupsFromElement(p.Value);
                        }
                    }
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

                var (residentFound, providers) = FindProviders(db, residentId, serviceType, groups);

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

        // ====================================================================================
        //  Provider dhoondne ka asal hisaab (ek ek step)
        // ====================================================================================
        private static (bool residentFound, List<object> providers) FindProviders(
            AppDbContext db, int residentId, string serviceType, List<RequestGroup> groups)
        {
            var empty = new List<object>();

            // Step 1: resident ki location (nayi address)
            var residentAddress = Helpers.LatestAddress(db, residentId);

            if (residentAddress == null)
            {
                return (false, empty);
            }

            groups = ScheduleLogic.NormalizeGroups(groups);

            if (groups.Count == 0)
            {
                return (true, empty);
            }

            // Step 2: sahi service ke providers (naam, ya service id, ya aam naam jaise "milkman")
            string wanted = serviceType.ToLower();
            var milkNames = new[] { "milkman", "milk delivery", "milk" };
            var newspaperNames = new[] { "newspaper", "newspaper boy", "newspaper collector" };
            var garbageNames = new[] { "garbage collector", "garbage", "waste collection" };

            var allProviders = (from sp in db.ServiceProviders
                                join u in db.Users on sp.UserId equals u.UserId
                                join s in db.Services on sp.ServiceId equals s.ServiceId
                                where u.Role == "PROVIDER" && u.UserId != residentId
                                select new
                                {
                                    sp.ProviderId,
                                    sp.ServiceRadiusKm,
                                    sp.Rating,
                                    u.UserId,
                                    u.UserName,
                                    u.UserEmail,
                                    u.ContactNo,
                                    s.ServiceId,
                                    s.ServiceName
                                }).ToList();

            var sameService = allProviders.Where(x =>
                x.ServiceName.ToLower() == wanted
                || x.ServiceId.ToString() == serviceType
                || (milkNames.Contains(wanted) && x.ServiceId == 1)
                || (newspaperNames.Contains(wanted) && x.ServiceId == 3)
                || (garbageNames.Contains(wanted) && x.ServiceId == 2)).ToList();

            // Step 3: doori. Provider apne radius ke andar hona chahiye
            var addresses = Helpers.LatestAddresses(db, sameService.Select(x => x.UserId).ToList());

            var candidates = (from x in sameService
                              where addresses.ContainsKey(x.UserId)
                              let address = addresses[x.UserId]
                              let distance = Helpers.DistanceKm(
                                  (double)residentAddress.Latitude, (double)residentAddress.Longitude,
                                  (double)address.Latitude, (double)address.Longitude)
                              where distance <= x.ServiceRadiusKm
                              orderby distance
                              select new
                              {
                                  x.ProviderId,
                                  x.ServiceRadiusKm,
                                  x.Rating,
                                  x.UserId,
                                  x.UserName,
                                  x.UserEmail,
                                  x.ContactNo,
                                  x.ServiceId,
                                  x.ServiceName,
                                  address.Area,
                                  address.AddressLine,
                                  address.Latitude,
                                  address.Longitude,
                                  Distance = distance
                              }).ToList();

            if (candidates.Count == 0)
            {
                return (true, empty);
            }

            // Step 4: in providers ki shifts, prices aur maujooda subscriptions ek saath mangwao
            var ids = candidates.Select(c => c.ProviderId).Distinct().ToList();

            var shiftRows = db.Shifts
                .Where(s => ids.Contains(s.ProviderId))
                .Select(s => new
                {
                    s.ProviderId,
                    s.Days,
                    s.StartTime,
                    s.EndTime
                })
                .ToList();

            var priceRows = (from pp in db.ProviderPrices
                             join p in db.Products on pp.ProductId equals p.ProductId
                             where ids.Contains(pp.ProviderId)
                             select new { pp.ProviderId, p.ProductId, p.ProductName, p.Unit, pp.Price }).ToList();

            var subRows = db.Subscriptions
                .Where(s => ids.Contains(s.ProviderId) && s.Status == "ACTIVE")
                .Select(s => new
                {
                    s.ProviderId,
                    s.Schedule,
                    s.VisitTime,
                    s.VisitEndTime,
                    s.GroupsJson
                })
                .ToList();

            // Step 5: har candidate ko check karo
            var matched = new List<object>();

            foreach (var c in candidates)
            {
                int providerId = c.ProviderId;
                bool garbage = ScheduleLogic.IsGarbageService(c.ServiceName);

                // 5a. shifts: jis provider ne din/time save nahi kiye wo book nahi ho sakta
                var shifts = shiftRows.Where(r => r.ProviderId == providerId).Select(r => new ShiftWindow
                {
                    Days = ScheduleLogic.ExpandDays(r.Days),
                    Start = r.StartTime,
                    End = r.EndTime,
                }).ToList();

                if (shifts.Count == 0)
                {
                    continue;
                }

                // 5b. prices
                var prices = new Dictionary<string, decimal>();
                var priceList = new List<object>();

                foreach (var r in priceRows.Where(r => r.ProviderId == providerId))
                {
                    prices[ScheduleLogic.NormalizeProduct(r.ProductName)] = r.Price;
                    priceList.Add(new { productId = r.ProductId, productName = r.ProductName, unit = r.Unit, price = r.Price });
                }

                // 5c. resident ke har din/time ko shifts cover karein, aur (garbage ke ilawa) har product ki price ho
                bool ok = true;

                foreach (var g in groups)
                {
                    ScheduleLogic.TryParseTime(g.From, out TimeSpan gFrom);
                    ScheduleLogic.TryParseTime(g.To, out TimeSpan gTo);

                    foreach (var day in g.Days)
                    {
                        if (!ScheduleLogic.ShiftsCover(shifts, day, gFrom, gTo))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok) break;

                    if (!garbage)
                    {
                        foreach (var item in g.Items)
                        {
                            if (!prices.ContainsKey(ScheduleLogic.NormalizeProduct(item.ProductName)))
                            {
                                ok = false;
                                break;
                            }
                        }
                    }
                    if (!ok) break;
                }

                if (!ok)
                {
                    continue;
                }

                // 5d. capacity: ek ghante mein max 6 residents
                var existing = subRows.Where(r => r.ProviderId == providerId)
                    .Select(r => ScheduleLogic.GroupsOfSubscription(r.Schedule, r.VisitTime, r.VisitEndTime, r.GroupsJson))
                    .ToList();

                var (hasRoom, free) = ScheduleLogic.CheckCapacity(groups, existing, shifts);

                if (!hasRoom)
                {
                    continue;
                }

                // 5e. price ka andaza
                var (monthly, daily, lines) = ScheduleLogic.Estimate(groups, prices);

                // Jawab (naam wahi jo purani SQL se aate the, frontend inhi se padhta hai)
                matched.Add(new
                {
                    provider_id = providerId,
                    user_id = c.UserId,
                    user_name = c.UserName,
                    user_email = c.UserEmail,
                    contact_no = c.ContactNo,
                    service_id = c.ServiceId,
                    service_type = c.ServiceName,
                    service_radius_km = c.ServiceRadiusKm,
                    rating = c.Rating,
                    area = c.Area,
                    address_line = c.AddressLine,
                    latitude = c.Latitude,
                    longitude = c.Longitude,
                    distance = c.Distance,
                    slots_available = free,
                    slots_booked = ScheduleLogic.MaxResidentsPerHour - free,
                    max_capacity = ScheduleLogic.MaxResidentsPerHour,
                    price_list = priceList,
                    price_lines = lines,
                    estimated_monthly = monthly,
                    estimated_daily_rate = daily
                });
            }

            return (true, matched);
        }

        // Provider + User + Service ko jod kar list (GetAll / GetById / GetByUserId / GetByServiceId ke liye)
        private static List<MyProviderInfo> LoadProviders(AppDbContext db, Expression<Func<ServiceProviderEntity, bool>>? filter)
        {
            IQueryable<ServiceProviderEntity> providers = db.ServiceProviders;

            if (filter != null)
            {
                providers = providers.Where(filter);
            }

            return (from sp in providers
                    join u in db.Users on sp.UserId equals u.UserId
                    join s in db.Services on sp.ServiceId equals s.ServiceId
                    select new MyProviderInfo
                    {
                        ProviderId = sp.ProviderId,
                        UserId = sp.UserId,
                        UserName = u.UserName,
                        UserEmail = u.UserEmail,
                        ContactNo = u.ContactNo,
                        ServiceRadiusKm = sp.ServiceRadiusKm,
                        ServiceId = sp.ServiceId,
                        ServiceName = s.ServiceName,
                        Rating = sp.Rating
                    }).ToList();
        }
    }

    // Provider ki details (JSON mein: providerId, userName, serviceName, ...)
    public class MyProviderInfo
    {
        public int ProviderId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public string? ContactNo { get; set; }
        public int ServiceRadiusKm { get; set; }
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = "";
        public decimal Rating { get; set; }
    }

    // Qareebi provider (GET /nearby/{userId})
    public class MyNearbyServiceProvider
    {
        public int ProviderId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = "";
        public string? ContactNo { get; set; }
        public int ServiceRadiusKm { get; set; }
        public string ServiceName { get; set; } = "";
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string? Area { get; set; }
        public double DistanceKm { get; set; }
    }
}