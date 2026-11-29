using System.Globalization;
using System.Text.Json;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /servicerequest  -  resident provider ko request bhejta hai, provider accept / reject karta hai
    [ApiController]
    [Route("api/my/servicerequest")]
    [Route("api/servicerequest")]
    public class ServiceRequestController : ControllerBase
    {
        private readonly AppDbContext db;

        public ServiceRequestController(AppDbContext context)
        {
            db = context;
        }

        // ------------------------------------------------------------------------------------
        // POST /servicerequest       (aur /residents/service-request)
        // Resident EK provider ko request bhejta hai.
        // body: { residentId, providerId, startDate, notes,
        //         groups: [ { days:["Mon","Wed"], from:"06:00", to:"07:00",
        //                     items:[ { productName:"Cow Milk", quantity:1 } ] } ] }
        // Yahan dobara check hota hai (din, time, products, capacity) taake provider ke paas
        // aisi request kabhi na pahunche jo wo poori nahi kar sakta.
        // ------------------------------------------------------------------------------------
        [HttpPost]
        [HttpPost("/api/my/residents/service-request")]
        [HttpPost("/api/residents/service-request")]
        public IActionResult CreateServiceRequest([FromBody] JsonElement body)
        {
            int residentId = ReadInt(body, "residentId");
            int providerId = ReadInt(body, "providerId");
            string notes = ReadString(body, "notes");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {
                // 1. Service provider tay karta hai (app ka bheja hua text nahi)
                var provider = (from sp in db.ServiceProviders
                                join s in db.Services on sp.ServiceId equals s.ServiceId
                                join u in db.Users on sp.UserId equals u.UserId
                                where sp.ProviderId == providerId
                                select new
                                {
                                    ProviderUserId = sp.UserId,
                                    ServiceId = sp.ServiceId,
                                    ServiceName = s.ServiceName
                                }).FirstOrDefault();

                if (provider == null)
                {
                    return NotFound(new { message = "Service provider not found." });
                }

                int serviceId = provider.ServiceId;
                string serviceName = provider.ServiceName;

                // 2. Groups (din + time + products)
                List<RequestGroup> groups = new();
                foreach (var p in body.EnumerateObject())
                {
                    if (string.Equals(p.Name, "groups", StringComparison.OrdinalIgnoreCase))
                    {
                        groups = ScheduleLogic.GroupsFromElement(p.Value);
                    }
                }

                if (groups.Count == 0)
                {
                    // purane andaaz ki request (selectedDays + fromTime + toTime)
                    var days = new List<string>();
                    foreach (var p in body.EnumerateObject())
                    {
                        if (!string.Equals(p.Name, "selectedDays", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (p.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var d in p.Value.EnumerateArray())
                            {
                                days.Add(d.GetString() ?? "");
                            }
                        }
                        else
                        {
                            days.AddRange(ScheduleLogic.ExpandDays(p.Value.GetString()));
                        }
                    }

                    groups.Add(new RequestGroup
                    {
                        Days = days.Count > 0 ? days : ScheduleLogic.Week.ToList(),
                        From = ReadString(body, "fromTime", "06:00:00"),
                        To = ReadString(body, "toTime", "07:00:00")
                    });
                    groups = ScheduleLogic.NormalizeGroups(groups);
                }

                if (groups.Count == 0)
                {
                    return BadRequest(new { message = "Select at least one day." });
                }

                // 3. Kya ye provider sach mein ye request poori kar sakta hai?
                string? problem = ValidateAgainstProvider(db, providerId, serviceName, groups);
                if (problem != null)
                {
                    return BadRequest(new { message = problem });
                }

                // 4. Wohi pending request do baar na bane ("Confirm" par double tap)
                bool duplicate = db.ServiceRequests.Any(r => r.ResidentId == residentId && r.ProviderId == providerId && r.Status == "PENDING");
                if (duplicate)
                {
                    return Conflict(new { message = "You already have a pending request with this provider. Wait for his answer." });
                }

                // 5. Start date
                DateTime startDate = ReadStartDate(ReadString(body, "startDate"));

                var allDays = ScheduleLogic.AllDays(groups);
                string daysString = string.Join(",", allDays.Select(ScheduleLogic.FullDayName));
                var (outerFrom, outerTo) = ScheduleLogic.OuterWindow(groups);

                var request = new ServiceRequestEntity
                {
                    ResidentId = residentId,
                    ProviderId = providerId,
                    ServiceId = serviceId,
                    StartDate = startDate,
                    SelectedDays = daysString,
                    FromTime = TimeSpan.Parse(ScheduleLogic.ToHms(outerFrom)),
                    ToTime = TimeSpan.Parse(ScheduleLogic.ToHms(outerTo)),
                    Status = "PENDING",
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 480 ? notes.Substring(0, 480) : notes),
                    GroupsJson = ScheduleLogic.GroupsToJson(groups)
                };

                db.ServiceRequests.Add(request);
                db.SaveChanges();

                int requestId = request.RequestId;

                // 6. Provider ko batao (fail ho to request phir bhi ban chuki hai)
                try
                {
                    string resName = db.Users
                        .Where(u => u.UserId == residentId)
                        .Select(u => u.UserName)
                        .FirstOrDefault() ?? "Resident";

                    string summary = string.Join(" | ", groups.Select(g =>
                        $"{string.Join(",", g.Days)} {g.From.Substring(0, 5)}-{g.To.Substring(0, 5)}" +
                        (g.Items.Count > 0 ? $" ({string.Join(", ", g.Items.Select(i => $"{i.ProductName} x{i.Quantity:0.##}"))})" : "")));

                    if (summary.Length > 300)
                    {
                        summary = summary.Substring(0, 297) + "...";
                    }

                    Helpers.AddNotification(db, provider.ProviderUserId, "New Service Request",
                        $"{resName} requested {serviceName}: {summary}", "REQUEST");
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[Notification] provider notification failed: " + ex.Message);
                }

                var prices = Helpers.PriceMap(db, providerId);
                var (monthly, _, _) = ScheduleLogic.Estimate(groups, prices);

                return StatusCode(201, new
                {
                    message = "Service request sent successfully",
                    requestId,
                    status = "PENDING",
                    estimatedMonthly = monthly
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Service request failed: " + ex.Message });
            }
        }

        // GET /servicerequest/provider/1   -> provider ke paas aayi saari requests
        [HttpGet("provider/{providerId}")]
        public IActionResult GetByProvider(int providerId)
        {
            try
            {
                var rows = (from sr in db.ServiceRequests
                            join u in db.Users on sr.ResidentId equals u.UserId
                            join s in db.Services on sr.ServiceId equals s.ServiceId
                            where sr.ProviderId == providerId
                            orderby sr.RequestId descending
                            select new
                            {
                                sr.RequestId,
                                sr.ResidentId,
                                ResidentName = u.UserName,
                                ResidentContact = u.ContactNo,
                                sr.ProviderId,
                                sr.ServiceId,
                                ServiceName = s.ServiceName,
                                sr.StartDate,
                                sr.SelectedDays,
                                sr.FromTime,
                                sr.ToTime,
                                sr.Status,
                                sr.Notes,
                                sr.GroupsJson,
                                sr.CreatedAt
                            }).ToList();

                var addresses = Helpers.LatestAddresses(db, rows.Select(r => r.ResidentId).Distinct().ToList());

                return Ok(rows.Select(r =>
                {
                    addresses.TryGetValue(r.ResidentId, out var address);

                    return new
                    {
                        r.RequestId,
                        r.ResidentId,
                        r.ResidentName,
                        r.ResidentContact,
                        ResidentAddress = Helpers.JoinAddress(address),
                        r.ProviderId,
                        r.ServiceId,
                        r.ServiceName,
                        r.StartDate,
                        r.SelectedDays,
                        r.FromTime,
                        r.ToTime,
                        r.Status,
                        r.Notes,
                        r.GroupsJson,
                        r.CreatedAt
                    };
                }).ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /servicerequest/resident/1   -> resident ki bheji hui saari requests
        [HttpGet("resident/{residentId}")]
        public IActionResult GetByResident(int residentId)
        {
            try
            {
                var rows = (from sr in db.ServiceRequests
                            join sp in db.ServiceProviders on sr.ProviderId equals sp.ProviderId
                            join up in db.Users on sp.UserId equals up.UserId
                            join s in db.Services on sr.ServiceId equals s.ServiceId
                            where sr.ResidentId == residentId
                            orderby sr.RequestId descending
                            select new
                            {
                                RequestId = sr.RequestId,
                                ResidentId = sr.ResidentId,
                                ProviderId = sr.ProviderId,
                                ProviderName = up.UserName,
                                ProviderContact = up.ContactNo,
                                ServiceId = sr.ServiceId,
                                ServiceName = s.ServiceName,
                                StartDate = sr.StartDate,
                                SelectedDays = sr.SelectedDays,
                                FromTime = sr.FromTime,
                                ToTime = sr.ToTime,
                                Status = sr.Status,
                                Notes = sr.Notes,
                                GroupsJson = sr.GroupsJson,
                                CreatedAt = sr.CreatedAt
                            }).ToList();

                return Ok(rows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /servicerequest/5/accept
        // Request qubool: capacity check, price ka hisaab, Subscription ban jati hai, resident ko notification.
        [HttpPost("{requestId}/accept")]
        public IActionResult AcceptRequest(int requestId)
        {
            try
            {
                var req = db.ServiceRequests
                    .Where(r => r.RequestId == requestId)
                    .FirstOrDefault();

                if (req == null)
                {
                    return NotFound(new { message = "Service request not found." });
                }

                var info = LoadInfo(db, req);
                if (info == null)
                {
                    return NotFound(new { message = "Service request not found." });
                }

                // Jawab de di gayi request dobara qubool nahi ho sakti (dusri subscription ban jati)
                if (!string.Equals(req.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = $"This request is already {req.Status.ToLowerInvariant()}." });
                }

                int providerId = req.ProviderId;
                var groups = ScheduleLogic.GroupsOfSubscription(req.SelectedDays, req.FromTime.ToString(), req.ToTime.ToString(), req.GroupsJson);

                // Capacity: ek ghante mein max 6 residents (provider ki dusri ACTIVE subscriptions ke saath)
                var shifts = Helpers.ShiftWindows(db, providerId);
                var existing = ExistingGroups(db, providerId);

                var (hasRoom, _) = ScheduleLogic.CheckCapacity(groups, existing, shifts);
                if (!hasRoom)
                {
                    return BadRequest(new
                    {
                        message = "Cannot accept request. You have reached the maximum capacity of 6 residents for this 1-hour time slot (10 mins per resident)."
                    });
                }

                // Daily rate = provider ki apni price list x resident ne jo mangwaya
                // (price na ho to rate 0 rehta hai, app "price not set" dikhati hai)
                var prices = Helpers.PriceMap(db, providerId);
                var (monthly, dailyRate, _) = ScheduleLogic.Estimate(groups, prices);

                var allDays = ScheduleLogic.AllDays(groups);
                var (outerFrom, outerTo) = ScheduleLogic.OuterWindow(groups);

                req.Status = "ACCEPTED";

                var subscription = new SubscriptionEntity
                {
                    RequestId = requestId,
                    ResidentId = req.ResidentId,
                    ProviderId = providerId,
                    ServiceId = req.ServiceId,
                    StartDate = req.StartDate.Date,
                    ProductDetails = ScheduleLogic.Describe(groups),
                    Schedule = string.Join(",", allDays.Select(ScheduleLogic.FullDayName)),
                    VisitTime = ScheduleLogic.ToHms(outerFrom),
                    VisitEndTime = ScheduleLogic.ToHms(outerTo),
                    DailyRate = dailyRate,
                    GroupsJson = ScheduleLogic.GroupsToJson(groups),
                    Status = "ACTIVE"
                };
                db.Subscriptions.Add(subscription);

                Helpers.AddNotification(db, req.ResidentId,
                    "Service Request Accepted! ðŸŽ‰",
                    $"{info.ProviderName} accepted your {info.ServiceName} request. Visit time: {ScheduleLogic.ToHms(outerFrom).Substring(0, 5)} - {ScheduleLogic.ToHms(outerTo).Substring(0, 5)}. Service is now active!",
                    "REQUEST");

                // Request ka status, subscription aur notification ek saath save hote hain
                db.SaveChanges();

                return Ok(new { message = "Request accepted and subscription activated!", subscriptionId = subscription.SubscriptionId, estimatedMonthly = monthly });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /servicerequest/5/reject
        [HttpPost("{requestId}/reject")]
        public IActionResult RejectRequest(int requestId)
        {
            try
            {
                var req = db.ServiceRequests
                    .Where(r => r.RequestId == requestId)
                    .FirstOrDefault();

                if (req == null)
                {
                    return NotFound(new { message = "Service request not found." });
                }

                var info = LoadInfo(db, req);
                if (info == null)
                {
                    return NotFound(new { message = "Service request not found." });
                }

                if (!string.Equals(req.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = $"This request is already {req.Status.ToLowerInvariant()}." });
                }

                req.Status = "REJECTED";

                // Resident ko batao
                Helpers.AddNotification(db, req.ResidentId,
                    "Service Request Rejected âŒ",
                    $"{info.ProviderName} rejected your {info.ServiceName} request. You can search and send the request to another service provider.",
                    "REQUEST");

                db.SaveChanges();

                return Ok(new { message = "Request rejected." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // =====================================================================
        // Chhote helper
        // =====================================================================

        private class RequestInfo
        {
            public string ServiceName { get; set; } = "";
            public string ProviderName { get; set; } = "";
        }

        // Request ki service ka naam aur provider ka naam (nahi mile to null)
        private static RequestInfo? LoadInfo(AppDbContext db, ServiceRequestEntity req)
        {
            int serviceId = req.ServiceId;
            int providerId = req.ProviderId;

            string? serviceName = db.Services
                .Where(s => s.ServiceId == serviceId)
                .Select(s => s.ServiceName)
                .FirstOrDefault();

            string? providerName = (from sp in db.ServiceProviders
                                    join up in db.Users on sp.UserId equals up.UserId
                                    where sp.ProviderId == providerId
                                    select up.UserName).FirstOrDefault();

            if (serviceName == null || providerName == null)
            {
                return null;
            }

            return new RequestInfo { ServiceName = serviceName, ProviderName = providerName };
        }

        // Provider ki ACTIVE subscriptions ke groups (capacity check ke liye)
        private static List<List<RequestGroup>> ExistingGroups(AppDbContext db, int providerId)
        {
            return db.Subscriptions
                .Where(s => s.ProviderId == providerId && s.Status == "ACTIVE")
                .Select(s => new
                {
                    s.Schedule,
                    s.VisitTime,
                    s.VisitEndTime,
                    s.GroupsJson
                })
                .ToList()
                .Select(s => ScheduleLogic.GroupsOfSubscription(s.Schedule, s.VisitTime, s.VisitEndTime, s.GroupsJson))
                .ToList();
        }

        // null = provider ye request pooori kar sakta hai; warna wajah (resident ko dikhai jati hai)
        private static string? ValidateAgainstProvider(AppDbContext db, int providerId, string serviceName, List<RequestGroup> groups)
        {
            var shifts = Helpers.ShiftWindows(db, providerId);
            var prices = Helpers.PriceMap(db, providerId);
            bool garbage = ScheduleLogic.IsGarbageService(serviceName);

            foreach (var g in groups)
            {
                ScheduleLogic.TryParseTime(g.From, out var f);
                ScheduleLogic.TryParseTime(g.To, out var t);

                foreach (var day in g.Days)
                {
                    if (!ScheduleLogic.ShiftsCover(shifts, day, f, t))
                    {
                        return $"This provider does not work on {ScheduleLogic.FullDayName(day)} between {g.From.Substring(0, 5)} and {g.To.Substring(0, 5)}.";
                    }
                }

                if (!garbage)
                {
                    foreach (var item in g.Items)
                    {
                        if (!prices.ContainsKey(ScheduleLogic.NormalizeProduct(item.ProductName)))
                        {
                            return $"This provider does not sell {item.ProductName}.";
                        }
                    }
                }
            }

            var existing = ExistingGroups(db, providerId);
            var (ok, _) = ScheduleLogic.CheckCapacity(groups, existing, shifts);

            if (!ok)
            {
                return "This provider is fully booked for the selected time (maximum 6 residents per hour).";
            }

            return null;
        }

        // "2026-12-01" (ya koi bhi tareekh wala text) -> DateTime. Samajh na aaye to aaj ki tareekh.
        private static DateTime ReadStartDate(string rawDate)
        {
            if (string.IsNullOrWhiteSpace(rawDate))
            {
                return DateTime.Today;
            }

            if (DateTime.TryParse(rawDate, out DateTime parsed))
            {
                return parsed.Date;
            }

            if (rawDate.Length >= 10 &&
                DateTime.TryParseExact(rawDate.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime first10))
            {
                return first10;
            }

            return DateTime.Today;
        }

        // JSON body se value padhna (naam ka capital / small hona farq nahi karta)
        private static int ReadInt(JsonElement body, string name)
        {
            foreach (var p in body.EnumerateObject())
            {
                if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (p.Value.ValueKind == JsonValueKind.Number)
                {
                    return p.Value.GetInt32();
                }

                if (int.TryParse(p.Value.GetString(), out var v))
                {
                    return v;
                }
            }
            return 0;
        }

        private static string ReadString(JsonElement body, string name, string fallback = "")
        {
            foreach (var p in body.EnumerateObject())
            {
                if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (p.Value.ValueKind == JsonValueKind.String)
                {
                    return p.Value.GetString() ?? fallback;
                }

                if (p.Value.ValueKind != JsonValueKind.Null && p.Value.ValueKind != JsonValueKind.Undefined)
                {
                    return p.Value.ToString() ?? fallback;
                }
            }
            return fallback;
        }
    }
}

