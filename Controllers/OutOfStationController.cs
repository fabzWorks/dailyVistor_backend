using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    // /outofstation  -  chutti par jana (services pause ya padosi ko do) aur har service ka decision
    [ApiController]
    [Route("api/my/outofstation")]
    [Route("api/outofstation")]
    public class OutOfStationController : ControllerBase
    {
        private readonly AppDbContext db;

        public OutOfStationController(AppDbContext context)
        {
            db = context;
        }

        // ------------------------------------------------------------------------------------
        // GET /outofstation/user/1   -> user ki saari chuttiyan, naye din sab se pehle
        // ------------------------------------------------------------------------------------
[HttpGet("user/{userId}")]
public IActionResult GetByUser(int userId)
{
    try
    {
        var list = db.OutOfStations
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.StartDate)
            .Select(o => new
            {
                o.OosId,
                o.UserId,
                o.UserRole,
                o.StartDate,
                o.EndDate,
                o.Action,
                o.AlternateId,

                // Alternate ho to uska naam/phone, na ho to null
                AlternateName = db.Alternates
                    .Where(a => a.AlternateId == o.AlternateId)
                    .Select(a => a.Name)
                    .FirstOrDefault(),

                AlternatePhone = db.Alternates
                    .Where(a => a.AlternateId == o.AlternateId)
                    .Select(a => a.Phone)
                    .FirstOrDefault(),

                o.Status,
                o.CreatedAt,

                // ---- User ka data: naam, email, phone, role (RESIDENT / PROVIDER) ----
                UserName = db.Users
                    .Where(u => u.UserId == o.UserId)
                    .Select(u => u.UserName)
                    .FirstOrDefault(),

                UserEmail = db.Users
                    .Where(u => u.UserId == o.UserId)
                    .Select(u => u.UserEmail)
                    .FirstOrDefault(),

                ContactNo = db.Users
                    .Where(u => u.UserId == o.UserId)
                    .Select(u => u.ContactNo)
                    .FirstOrDefault(),

                Role = db.Users
                    .Where(u => u.UserId == o.UserId)
                    .Select(u => u.Role)
                    .FirstOrDefault(),

                // ---- User ka sab se naya address ----
                Address = db.Addresses
                    .Where(a => a.UserId == o.UserId)
                    .OrderByDescending(a => a.AddressId)
                    .Select(a => new
                    {
                        a.AddressId,
                        a.Latitude,
                        a.Longitude,
                        a.City,
                        a.Area,
                        a.AddressLine
                    })
                    .FirstOrDefault(),

                // ---- User ki subscriptions: resident ho to apni, provider ho to apne clients ki ----
                Subscriptions = db.Subscriptions
                    .Where(s => s.ResidentId == o.UserId
                             || db.ServiceProviders.Any(sp => sp.ProviderId == s.ProviderId && sp.UserId == o.UserId))
                    .Select(s => new
                    {
                        s.SubscriptionId,
                        s.ResidentId,
                        s.ProviderId,
                        s.ServiceId,
                        ServiceName = db.Services
                            .Where(x => x.ServiceId == s.ServiceId)
                            .Select(x => x.ServiceName)
                            .FirstOrDefault(),
                        s.ProductDetails,
                        s.Schedule,
                        s.VisitTime,
                        s.VisitEndTime,
                        s.DailyRate,
                        s.StartDate,
                        s.Status
                    })
                    .ToList()
            })
            .ToList();

        return Ok(list);
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}
        // ------------------------------------------------------------------------------------
        // POST /outofstation?userId=1&userRole=RESIDENT&startDate=2026-12-01&endDate=2026-12-05&action=PAUSE
        // Chutti save karo, aur doosri taraf ko notification bhejo.
        // ------------------------------------------------------------------------------------
        [HttpPost]
        public IActionResult Create(
            int userId,
            string userRole,
            DateTime startDate,
            DateTime endDate,
            string action = "PAUSE",
            int? alternateId = null)
        {
            try
            {
                var oos = new OutOfStationEntity
                {
                    UserId = userId,
                    UserRole = userRole,
                    StartDate = startDate,
                    EndDate = endDate,
                    Action = action,
                    AlternateId = alternateId,
                    Status = "ACTIVE"
                };
                db.OutOfStations.Add(oos);
                db.SaveChanges();

                // Notification bhejna zaroori nahi: fail ho jaye to chutti phir bhi save rehti hai
                try
                {
                    SendCreatedNotifications(db, userId, userRole, action, alternateId);
                    db.SaveChanges();
                }
                catch
                {
                }

                return Ok(new { message = "Out of Station saved successfully!", oosId = oos.OosId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // DELETE /outofstation/1?userId=1   -> chutti cancel (id = 0 ho to user ki ACTIVE chutti)
        // ------------------------------------------------------------------------------------
        [HttpDelete("{id}")]
        public IActionResult Cancel(int id, int userId)
        {
            try
            {
                var rows = db.OutOfStations
                    .Where(o => o.UserId == userId && (o.OosId == id || (id == 0 && o.Status == "ACTIVE")))
                    .ToList();

                foreach (var row in rows)
                {
                    row.Status = "CANCELLED";
                }
                db.SaveChanges();

                // Provider ko batao ke resident wapas aa gaya, services resume
                try
                {
                    string? residentName = db.Users
                        .Where(u => u.UserId == userId)
                        .Select(u => u.UserName)
                        .FirstOrDefault();

                    var providerUserIds = (from s in db.Subscriptions
                                           join sp in db.ServiceProviders on s.ProviderId equals sp.ProviderId
                                           where s.ResidentId == userId && s.Status == "ACTIVE"
                                           select sp.UserId).ToList();

                    foreach (var providerUserId in providerUserIds)
                    {
                        Helpers.AddNotification(db, providerUserId, "Services Resumed",
                            residentName + " has resumed regular services.", "VISIT");
                    }
                    db.SaveChanges();
                }
                catch
                {
                }

                return Ok(new { message = "Out of Station period cancelled" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /outofstation/5/decisions   -> chutti ke har din, har service ka faisla
        // ------------------------------------------------------------------------------------
        [HttpGet("{oosId:int}/decisions")]
        public IActionResult GetDecisions(int oosId)
        {
            try
            {
                var list = (from d in db.OutOfStationDecisions
                            join alt in db.Alternates on d.AlternateId equals (int?)alt.AlternateId into altGroup
                            from alt in altGroup.DefaultIfEmpty()
                            where d.OosId == oosId
                            orderby d.ServiceDate, d.SubscriptionId
                            select new
                            {
                                DecisionId = d.DecisionId,
                                OosId = d.OosId,
                                SubscriptionId = d.SubscriptionId,
                                ServiceDate = d.ServiceDate,
                                Action = d.Action,
                                AlternateId = d.AlternateId,
                                AlternateName = alt == null ? null : alt.Name,
                                Notes = d.Notes
                            }).ToList();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // PUT /outofstation/5/decisions
        // body: { "userId": 1, "decisions": [ { "subscriptionId": 3, "serviceDate": "2026-12-02",
        //                                       "action": "SKIP" or "ALTERNATE", "alternateId": 7, "notes": "..." } ] }
        // Purane faisle hata kar naye save karta hai. Koi galti ho to kuch bhi save nahi hota.
        // ------------------------------------------------------------------------------------
        [HttpPut("{oosId:int}/decisions")]
        public IActionResult SaveDecisions(int oosId, [FromBody] MySaveDecisionsRequest request)
        {
            try
            {
                // 1. Ye chutti isi user ki aur ACTIVE honi chahiye
                var oos = db.OutOfStations
                    .Where(o => o.OosId == oosId && o.UserId == request.UserId && o.Status == "ACTIVE")
                    .FirstOrDefault();

                if (oos == null)
                {
                    return NotFound(new { message = "Active Out of Station record not found." });
                }

                // 2. Pehle saare faislon ko check karo (kuch save karne se pehle)
                foreach (var item in request.Decisions)
                {
                    if (item.Action != "SKIP" && item.Action != "ALTERNATE")
                    {
                        return BadRequest(new { message = "Action must be SKIP or ALTERNATE." });
                    }

                    // service isi resident ki ho aur tareekh chutti ke andar ho
                    bool dateInRange = item.ServiceDate >= oos.StartDate && item.ServiceDate <= oos.EndDate;
                    bool subscriptionIsHis = db.Subscriptions.Any(s => s.SubscriptionId == item.SubscriptionId && s.ResidentId == oos.UserId);

                    if (!dateInRange || !subscriptionIsHis)
                    {
                        return BadRequest(new { message = "Selected service does not belong to this resident or date range." });
                    }

                    if (item.Action == "ALTERNATE")
                    {
                        if (item.AlternateId == null)
                        {
                            return BadRequest(new { message = "Choose an accepted alternate for alternate delivery." });
                        }

                        bool alternateIsValid = db.Alternates.Any(a =>
                            a.AlternateId == item.AlternateId &&
                            a.UserId == request.UserId &&
                            a.UserRole == "RESIDENT" &&
                            a.Status == "ACTIVE");

                        if (!alternateIsValid)
                        {
                            return BadRequest(new { message = "Selected alternate is not in your accepted alternate list." });
                        }
                    }
                }

                // 3. Sab theek: purane hatao, naye likho (ek transaction mein, adhoora save nahi hoga)
                using var transaction = db.Database.BeginTransaction();

                var oldDecisions = db.OutOfStationDecisions.Where(d => d.OosId == oosId).ToList();
                db.OutOfStationDecisions.RemoveRange(oldDecisions);
                db.SaveChanges();

                // Ek hi (service, din) do baar aaye to doosra pehle ko badal de
                var added = new Dictionary<string, OutOfStationDecisionEntity>();

                foreach (var item in request.Decisions)
                {
                    string key = item.SubscriptionId + "|" + item.ServiceDate.ToString("yyyy-MM-dd");

                    if (!added.TryGetValue(key, out var decision))
                    {
                        decision = new OutOfStationDecisionEntity
                        {
                            OosId = oosId,
                            SubscriptionId = item.SubscriptionId,
                            ServiceDate = item.ServiceDate
                        };
                        db.OutOfStationDecisions.Add(decision);
                        added[key] = decision;
                    }

                    decision.Action = item.Action;
                    decision.AlternateId = item.AlternateId;
                    decision.Notes = item.Notes;
                }

                db.SaveChanges();
                transaction.Commit();

                return Ok(new { message = "Per-service Out of Station decisions saved.", count = request.Decisions.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // Chutti shuru hone par doosri taraf ko notification (sirf banata hai, save caller karta hai)
        // ------------------------------------------------------------------------------------
        private static void SendCreatedNotifications(AppDbContext db, int userId, string userRole, string action, int? alternateId)
        {
            // alternateId na ho to koi row match nahi hoti aur alt null rehta hai
            var alt = db.Alternates
                .Where(a => alternateId != null && a.AlternateId == alternateId)
                .Select(a => new
                {
                    a.Name,
                    a.Address
                })
                .FirstOrDefault();

            string myName = db.Users
                .Where(u => u.UserId == userId)
                .Select(u => u.UserName)
                .FirstOrDefault() ?? "";

            if (userRole.ToUpper() == "RESIDENT")
            {
                // Resident chutti par: uske har ACTIVE service wale provider ko batao
                string detail = alt != null
                    ? "Deliver to " + alt.Name + " at " + (alt.Address ?? "neighbour house")
                    : "Services paused.";

                var providerUserIds = (from s in db.Subscriptions
                                       join sp in db.ServiceProviders on s.ProviderId equals sp.ProviderId
                                       where s.ResidentId == userId && s.Status == "ACTIVE"
                                       select sp.UserId).ToList();

                foreach (var providerUserId in providerUserIds)
                {
                    Helpers.AddNotification(db, providerUserId, "Resident Out of Station Notice",
                        myName + " is out of station (" + action + "). " + detail, "ALTERNATE");
                }
            }
            else if (userRole.ToUpper() == "PROVIDER")
            {
                // Provider chutti par: uske har ACTIVE resident ko batao
                string detail = alt != null
                    ? "Covered by colleague " + alt.Name
                    : "Services temporarily paused.";

                var residentIds = (from s in db.Subscriptions
                                   join sp in db.ServiceProviders on s.ProviderId equals sp.ProviderId
                                   where sp.UserId == userId && s.Status == "ACTIVE"
                                   select s.ResidentId).ToList();

                foreach (var residentId in residentIds)
                {
                    Helpers.AddNotification(db, residentId, "Provider Out of Station Notice",
                        myName + " is out of station. " + detail, "ALTERNATE");
                }
            }
        }
    }

    // ---- JSON jo PUT /decisions mein aata hai ----
    public class MySaveDecisionsRequest
    {
        public int UserId { get; set; }
        public List<MyDecisionItem> Decisions { get; set; } = new();
    }

    public class MyDecisionItem
    {
        public int SubscriptionId { get; set; }
        public DateTime ServiceDate { get; set; }
        public string Action { get; set; } = "";
        public int? AlternateId { get; set; }
        public string? Notes { get; set; }
    }
}

