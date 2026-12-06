using System.Text.Json;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace fyp2.Controllers
{
    // /subscriptions  -  resident aur provider ke beech chal rahi service (kab, kitne ka, kis time)
    [ApiController]
    [Route("api/my/subscription")]
    [Route("api/subscription")]
    [Route("api/my/subscriptions")]
    [Route("api/subscriptions")]
    public class SubscriptionController : ControllerBase
    {
        private readonly AppDbContext db;

        public SubscriptionController(AppDbContext context)
        {
            db = context;
        }

        // GET /subscriptions/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                // Subscription + resident (User) + Service ko jodo
                var sub = (from s in db.Subscriptions
                           join u in db.Users on s.ResidentId equals u.UserId
                           join srv in db.Services on s.ServiceId equals srv.ServiceId
                           where s.SubscriptionId == id
                           select new
                           {
                               SubscriptionId = s.SubscriptionId,
                               RequestId = s.RequestId,
                               ResidentId = s.ResidentId,
                               ResidentName = u.UserName,
                               ResidentContact = u.ContactNo,
                               ProviderId = s.ProviderId,
                               ServiceId = s.ServiceId,
                               ServiceName = srv.ServiceName,
                               ProductDetails = s.ProductDetails,
                               Schedule = s.Schedule,
                               VisitTime = s.VisitTime,
                               VisitEndTime = s.VisitEndTime,
                               DailyRate = s.DailyRate,
                               GroupsJson = s.GroupsJson,
                               StartDate = s.StartDate,
                               Status = s.Status,
                               CreatedAt = s.CreatedAt
                           }).FirstOrDefault();

                if (sub == null)
                {
                    return NotFound(new { message = "Subscription not found" });
                }

                return Ok(sub);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /subscriptions/resident/1   -> resident ki saari services (provider ki details ke saath)
        [HttpGet("resident/{residentId}")]
        public IActionResult GetByResident(int residentId)
        {
            try
            {
                DateTime today = DateTime.Today;

                var subs = (from s in Helpers.VisibleSubscriptions(db)
                            join srv in db.Services on s.ServiceId equals srv.ServiceId
                            where s.ResidentId == residentId
                            orderby s.SubscriptionId descending
select new
                            {
                                s.SubscriptionId,
                                s.RequestId,
                                s.ResidentId,
                                s.ProviderId,
                                s.ProductDetails,
                                s.Schedule,
                                s.VisitTime,
                                s.VisitEndTime,
                                s.DailyRate,
                                s.GroupsJson,
                                s.StartDate,
                                s.ServiceId,
                                s.Status,
                                s.CancellationRequestedAt,
                                s.CreatedAt,
                                ServiceName = srv.ServiceName
                            }).ToList();

                // Provider, uska user, address, out-of-station, alternate aur aaj ki attendance - sab ek ek baar mangwa lo
                var providerIds = subs.Select(x => x.ProviderId).Distinct().ToList();
                var providers = db.ServiceProviders
                    .Where(sp => providerIds.Contains(sp.ProviderId))
                    .Select(sp => new
                    {
                        sp.ProviderId,
                        sp.UserId
                    })
                    .ToList();

                var providerUserIds = providers.Select(sp => sp.UserId).Distinct().ToList();
                var users = db.Users
                    .Where(u => providerUserIds.Contains(u.UserId))
                    .Select(u => new
                    {
                        u.UserId,
                        u.UserName,
                        u.ContactNo
                    })
                    .ToList();
                var addresses = Helpers.LatestAddresses(db, providerUserIds);

                var oosList = db.OutOfStations
                    .Where(o => providerUserIds.Contains(o.UserId) && o.Status == "ACTIVE")
                    .OrderByDescending(o => o.OosId)
                    .Select(o => new
                    {
                        o.UserId,
                        o.AlternateId,
                        o.Action,
                        o.StartDate,
                        o.EndDate
                    })
                    .ToList();

                var alternateIds = oosList.Where(o => o.AlternateId != null).Select(o => o.AlternateId!.Value).Distinct().ToList();
                var alternates = db.Alternates
                    .Where(a => alternateIds.Contains(a.AlternateId))
                    .Select(a => new
                    {
                        a.AlternateId,
                        a.Name,
                        a.Phone,
                        a.Address
                    })
                    .ToList();

                var subIds = subs.Select(x => x.SubscriptionId).ToList();
                var attendance = db.Attendances
                    .Where(a => a.AttendanceDate == today && subIds.Contains(a.SubscriptionId))
                    .Select(a => new
                    {
                        a.SubscriptionId,
                        a.VisitStatus,
                        a.Status
                    })
                    .ToList();

                var result = new List<object>();

                foreach (var x in subs)
                {
                    var s = x;
                    var sp = providers.FirstOrDefault(p => p.ProviderId == s.ProviderId);
                    var up = sp == null ? null : users.FirstOrDefault(u => u.UserId == sp.UserId);

                    AddressEntity? pa = null;
                    if (up != null)
                    {
                        addresses.TryGetValue(up.UserId, out pa);
                    }

                    var oos = sp == null ? null : oosList.FirstOrDefault(o => o.UserId == sp.UserId);
                    var alt = oos?.AlternateId == null ? null : alternates.FirstOrDefault(a => a.AlternateId == oos.AlternateId);
                    var att = attendance.FirstOrDefault(a => a.SubscriptionId == s.SubscriptionId);

                    result.Add(new
                    {
                        SubscriptionId = s.SubscriptionId,
                        RequestId = s.RequestId,
                        ResidentId = s.ResidentId,
                        ProviderId = s.ProviderId,
                        ProviderUserId = sp?.UserId,
                        ProviderName = up?.UserName,
                        ProviderContact = up?.ContactNo,
                        ProviderAddress = Helpers.JoinAddress(pa),
                        GroupsJson = s.GroupsJson,
                        StartDate = s.StartDate,
                        ServiceId = s.ServiceId,
                        ServiceName = x.ServiceName,
                        ProductDetails = s.ProductDetails,
                        Schedule = s.Schedule,
                        VisitTime = s.VisitTime,
                        VisitEndTime = s.VisitEndTime,
                        DailyRate = s.DailyRate,
                        Status = s.Status,
                        CancellationRequestedAt = s.CancellationRequestedAt,
                        CreatedAt = s.CreatedAt,
                        ProviderIsOutOfStation = oos != null ? 1 : 0,
                        ProviderOosAction = oos?.Action,
                        ProviderAlternateName = alt?.Name,
                        ProviderAlternatePhone = alt?.Phone,
                        VisitStatus = att?.VisitStatus ?? "UPCOMING",
                        AttendanceStatus = att?.Status ?? "PENDING"
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /subscriptions/provider/1   -> provider ke saare clients
        [HttpGet("provider/{providerId}")]
        public IActionResult GetByProvider(int providerId)
        {
            try
            {
                DateTime today = DateTime.Today;

                var subs = (from s in Helpers.VisibleSubscriptions(db)
                            join u in db.Users on s.ResidentId equals u.UserId
                            join srv in db.Services on s.ServiceId equals srv.ServiceId
                            where s.ProviderId == providerId
                            orderby s.SubscriptionId descending
                            select new
                            {
                                s.SubscriptionId,
                                s.RequestId,
                                s.ResidentId,
                                s.ProviderId,
                                s.ProductDetails,
                                s.Schedule,
                                s.VisitTime,
                                s.VisitEndTime,
                                s.DailyRate,
                                s.GroupsJson,
                                s.StartDate,
                                s.ServiceId,
                                s.Status,
                                s.CancellationRequestedAt,
                                s.CreatedAt,
                                ResidentName = u.UserName,
                                ResidentContact = u.ContactNo,
                                ServiceName = srv.ServiceName
                            }).ToList();

                var providerUserId = db.ServiceProviders
                    .Where(sp => sp.ProviderId == providerId)
                    .Select(sp => (int?)sp.UserId)
                    .FirstOrDefault();

                var residentIds = subs.Select(x => x.ResidentId).Distinct().ToList();
                var addresses = Helpers.LatestAddresses(db, residentIds);

                // Resident ki chutti (out of station) aur uska alternate
                var oosList = db.OutOfStations
                    .Where(o => residentIds.Contains(o.UserId) && o.Status == "ACTIVE")
                    .OrderByDescending(o => o.OosId)
                    .Select(o => new
                    {
                        o.UserId,
                        o.AlternateId,
                        o.Action,
                        o.StartDate,
                        o.EndDate
                    })
                    .ToList();

                var alternateIds = oosList.Where(o => o.AlternateId != null).Select(o => o.AlternateId!.Value).Distinct().ToList();
                var alternates = db.Alternates
                    .Where(a => alternateIds.Contains(a.AlternateId))
                    .Select(a => new
                    {
                        a.AlternateId,
                        a.Name,
                        a.Phone,
                        a.Address
                    })
                    .ToList();

                var subIds = subs.Select(x => x.SubscriptionId).ToList();
                var attendance = db.Attendances
                    .Where(a => a.AttendanceDate == today && subIds.Contains(a.SubscriptionId))
                    .Select(a => new
                    {
                        a.SubscriptionId,
                        a.VisitStatus,
                        a.Status
                    })
                    .ToList();

                var result = new List<object>();

                foreach (var x in subs)
                {
                    var s = x;
                    addresses.TryGetValue(s.ResidentId, out var a);

                    var oos = oosList.FirstOrDefault(o => o.UserId == s.ResidentId);
                    var alt = oos?.AlternateId == null ? null : alternates.FirstOrDefault(z => z.AlternateId == oos.AlternateId);
                    var att = attendance.FirstOrDefault(z => z.SubscriptionId == s.SubscriptionId);

                    string address = Helpers.JoinAddress(a);

                    result.Add(new
                    {
                        SubscriptionId = s.SubscriptionId,
                        RequestId = s.RequestId,
                        ResidentId = s.ResidentId,
                        ResidentName = x.ResidentName,
                        ResidentContact = x.ResidentContact,
                        ResidentAddress = address == "" ? "Address not added" : address,
                        ResidentLatitude = a?.Latitude,
                        ResidentLongitude = a?.Longitude,
                        ProviderId = s.ProviderId,
                        ProviderUserId = providerUserId,
                        ServiceId = s.ServiceId,
                        ServiceName = x.ServiceName,
                        ProductDetails = s.ProductDetails,
                        Schedule = s.Schedule,
                        VisitTime = s.VisitTime,
                        VisitEndTime = s.VisitEndTime,
                        DailyRate = s.DailyRate,
                        Status = s.Status,
                        CancellationRequestedAt = s.CancellationRequestedAt,
                        CreatedAt = s.CreatedAt,
                        IsOutOfStation = oos != null ? 1 : 0,
                        OosAction = oos?.Action,
                        OosStartDate = oos?.StartDate,
                        OosEndDate = oos?.EndDate,
                        AlternateName = alt?.Name,
                        AlternatePhone = alt?.Phone,
                        AlternateAddress = alt?.Address,
                        GroupsJson = s.GroupsJson,
                        StartDate = s.StartDate,
                        VisitStatus = att?.VisitStatus ?? "UPCOMING",
                        AttendanceStatus = att?.Status ?? "PENDING"
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /subscriptions
        // body: { residentId, providerId, serviceId, productDetails, schedule, visitTime, visitEndTime, dailyRate, requestId }
        // Naya subscription banata hai. requestId ho to us ServiceRequest ko ACCEPTED kar deta hai.
        [HttpPost]
        public IActionResult Create([FromBody] JsonElement body)
        {
            try
            {
                var sub = new SubscriptionEntity
                {
                    RequestId = ReadNullableInt(body, "requestId"),
                    ResidentId = ReadInt(body, "residentId", 1),
                    ProviderId = ReadInt(body, "providerId", 1),
                    ServiceId = ReadInt(body, "serviceId", 1),
                    StartDate = DateTime.Today,
                    ProductDetails = ReadString(body, "productDetails", "Daily Service"),
                    Schedule = ReadString(body, "schedule", "Daily"),
                    VisitTime = ReadString(body, "visitTime", "07:00 AM"),
                    VisitEndTime = ReadString(body, "visitEndTime", "08:00 AM"),
                    DailyRate = ReadDecimal(body, "dailyRate", 200.00m),
                    Status = "ACTIVE"
                };

                db.Subscriptions.Add(sub);

                // Request se bana hai to request ko ACCEPTED kar do
                if (sub.RequestId.HasValue)
                {
                    var request = db.ServiceRequests
                    .Where(r => r.RequestId == sub.RequestId.Value)
                    .FirstOrDefault();
                    if (request != null)
                    {
                        request.Status = "ACCEPTED";
                    }
                }

                db.SaveChanges();

                return Ok(new { message = "Subscription activated successfully!", subscriptionId = sub.SubscriptionId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /subscriptions/1/status?status=PAUSED     (ACTIVE / PAUSED / COMPLETED)
        [HttpPut("{id}/status")]
        public IActionResult UpdateStatus(int id, string status = "ACTIVE")
        {
            try
            {
                status = status.ToUpperInvariant();
                using var transaction = db.Database.BeginTransaction(IsolationLevel.ReadCommitted);
                var sub = BillingCycles.LockSubscription(db, id);
                if (sub == null) return NotFound(new { message = "Subscription not found." });
                if (status == sub.Status) return Ok(new { message = $"Subscription status is {status}." });
                if (status == "COMPLETED" || sub.CancellationRequestedAt != null || sub.Status == "COMPLETED")
                {
                    return Conflict(new { message = "Use the resident cancellation flow to clear any outstanding payment first." });
                }
                if (status is not ("ACTIVE" or "PAUSED"))
                    return BadRequest(new { message = "Choose ACTIVE or PAUSED." });

                sub.Status = status;
                db.SaveChanges();
                transaction.Commit();
                return Ok(new { message = $"Subscription status updated to {status}" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // =====================================================================
        // JSON body se value padhne ke chhote helper (number ya "number" text, dono chalte hain)
        // =====================================================================
        private static int ReadInt(JsonElement body, string name, int fallback)
        {
            return ReadNullableInt(body, name) ?? fallback;
        }

        private static int? ReadNullableInt(JsonElement body, string name)
        {
            if (!body.TryGetProperty(name, out var prop))
            {
                return null;
            }

            if (prop.ValueKind == JsonValueKind.Number)
            {
                return prop.GetInt32();
            }

            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out int parsed))
            {
                return parsed;
            }

            return null;
        }

        private static decimal ReadDecimal(JsonElement body, string name, decimal fallback)
        {
            if (!body.TryGetProperty(name, out var prop))
            {
                return fallback;
            }

            if (prop.ValueKind == JsonValueKind.Number)
            {
                return prop.GetDecimal();
            }

            if (prop.ValueKind == JsonValueKind.String && decimal.TryParse(prop.GetString(), out decimal parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static string ReadString(JsonElement body, string name, string fallback)
        {
            if (body.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? fallback;
            }

            return fallback;
        }
    }
}

