using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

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
            int? alternateId = null,
            bool hasDecisions = false)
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
                    if (!hasDecisions || userRole != "RESIDENT")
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
                            join o in db.OutOfStations on d.OosId equals o.OosId
                            join s in Helpers.VisibleSubscriptions(db) on d.SubscriptionId equals s.SubscriptionId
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
                                CoverageStatus = o.UserRole == "RESIDENT" && d.CoverageStatus == "ACCEPTED" && d.RespondedAt == null
                                    ? "PENDING" : d.CoverageStatus,
                                d.RecipientUserId,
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
                using var transaction = db.Database.BeginTransaction();
                var oos = db.OutOfStations.FromSqlInterpolated($@"
                    SELECT * FROM OutOfStation WHERE oos_id = {oosId} AND user_id = {request.UserId}
                    AND status = 'ACTIVE' FOR UPDATE").ToList().SingleOrDefault();

                if (oos == null)
                {
                    return NotFound(new { message = "Active Out of Station record not found." });
                }

                var subscriberServices = oos.UserRole == "PROVIDER"
                    ? from s in db.Subscriptions
                      join p in db.ServiceProviders on s.ProviderId equals p.ProviderId
                      where p.UserId == oos.UserId
                      select s
                    : db.Subscriptions.Where(s => s.ResidentId == oos.UserId);
                var linkedAlternates = new Dictionary<int, int>();
                var services = subscriberServices.Where(s => s.Status == "ACTIVE").ToDictionary(s => s.SubscriptionId);
                var decisions = request.Decisions.GroupBy(d => (d.SubscriptionId, Date: d.ServiceDate.Date))
                    .Select(g => g.Last()).ToList();

                // Validate every decision before replacing the stored assignments.
                foreach (var item in decisions)
                {
                    if (item.Action != "SKIP" && item.Action != "ALTERNATE")
                    {
                        return BadRequest(new { message = "Action must be SKIP or ALTERNATE." });
                    }

                    var date = item.ServiceDate.Date;
                    if (date < oos.StartDate.Date || date > oos.EndDate.Date || date < DateTime.Today ||
                        !services.TryGetValue(item.SubscriptionId, out var subscription) ||
                        date < subscription.StartDate?.Date ||
                        !ScheduleLogic.DayMatches(subscription.Schedule, date.DayOfWeek.ToString()))
                    {
                        return BadRequest(new { message = "Select an active service scheduled for this date." });
                    }

                    if (item.Action == "ALTERNATE")
                    {
                        if (item.AlternateId == null)
                        {
                            return BadRequest(new { message = oos.UserRole == "PROVIDER"
                                ? "Choose a coworker who has accepted your invitation."
                                : "Choose a neighbour who has accepted your invitation." });
                        }

                        var alternate = db.Alternates.FirstOrDefault(a =>
                            a.AlternateId == item.AlternateId &&
                            a.UserId == request.UserId &&
                            a.UserRole == oos.UserRole &&
                            a.Status == "ACTIVE");

                        if (alternate?.LinkedUserId is not int recipientId)
                        {
                            return BadRequest(new { message = oos.UserRole == "PROVIDER"
                                ? "Choose someone from your Coworkers list."
                                : "Choose someone from your Neighbours list." });
                        }
                        linkedAlternates[alternate.AlternateId] = recipientId;
                    }
                }

                var oldDecisions = db.OutOfStationDecisions.Where(d => d.OosId == oosId).ToList();
                if (oldDecisions.Count > 0)
                {
                    var same = oldDecisions.Count == decisions.Count && decisions.All(item => oldDecisions.Any(old =>
                        old.SubscriptionId == item.SubscriptionId && old.ServiceDate == item.ServiceDate.Date &&
                        old.Action == item.Action && old.AlternateId == item.AlternateId && old.Notes == item.Notes));
                    return same
                        ? Ok(new { count = oldDecisions.Count })
                        : Conflict(new { message = "These decisions were already sent. Manage requests in Notifications." });
                }

                foreach (var item in decisions)
                {
                    int? recipientId = item.Action == "ALTERNATE" ? linkedAlternates[item.AlternateId!.Value] : null;
                    db.OutOfStationDecisions.Add(new OutOfStationDecisionEntity
                    {
                        OosId = oosId,
                        SubscriptionId = item.SubscriptionId,
                        ServiceDate = item.ServiceDate.Date,
                        Action = item.Action,
                        AlternateId = item.AlternateId,
                        Notes = item.Notes,
                        RecipientUserId = recipientId,
                        CoverageStatus = recipientId.HasValue ? "PENDING" : null
                    });
                }

                db.SaveChanges();
                transaction.Commit();

                return Ok(new { message = "Out of Station decisions saved.", count = decisions.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("coverage/{userId:int}")]
        public IActionResult CoverageRequests(int userId)
        {
            var rows = (from d in db.OutOfStationDecisions
                        join o in db.OutOfStations on d.OosId equals o.OosId
                        join s in Helpers.VisibleSubscriptions(db) on d.SubscriptionId equals s.SubscriptionId
                        join service in db.Services on s.ServiceId equals service.ServiceId
                        join provider in db.ServiceProviders on s.ProviderId equals provider.ProviderId
                        join providerUser in db.Users on provider.UserId equals providerUser.UserId
                        join resident in db.Users on s.ResidentId equals resident.UserId
                        join sender in db.Users on o.UserId equals sender.UserId
                        join recipient in db.Users on d.RecipientUserId equals (int?)recipient.UserId
                        let autoAccepted = o.UserRole == "RESIDENT" && d.CoverageStatus == "ACCEPTED" && d.RespondedAt == null
                        where d.CoverageStatus != null && (o.UserId == userId || recipient.UserId == userId ||
                            (o.UserRole == "RESIDENT" && o.Status == "ACTIVE" && d.Action == "ALTERNATE" &&
                             d.CoverageStatus == "ACCEPTED" && d.RespondedAt != null && s.Status == "ACTIVE" && providerUser.UserId == userId))
                        orderby (d.RespondedAt ?? d.CreatedAt) descending, d.DecisionId descending
                        select new
                        {
                            d.DecisionId, d.OosId, d.SubscriptionId, d.ServiceDate, d.CreatedAt, d.RespondedAt,
                            Status = o.Status == "CANCELLED" && d.CoverageStatus != "REJECTED" ? "CANCELLED"
                                : autoAccepted ? "PENDING" : d.CoverageStatus,
                            SenderId = o.UserId, SenderRole = o.UserRole, SenderName = sender.UserName,
                            ProviderUserId = providerUser.UserId,
                            RecipientId = recipient.UserId, RecipientName = recipient.UserName,
                            ServiceName = service.ServiceName, ProviderName = providerUser.UserName,
                            ResidentId = resident.UserId, ResidentName = resident.UserName,
                            s.AddressId, s.GroupsJson, s.VisitTime, s.VisitEndTime, s.ProductDetails
                        }).ToList();
            var addresses = Helpers.LatestAddresses(db, rows.Select(r => r.ResidentId)
                .Concat(rows.Where(r => r.SenderRole == "RESIDENT" && r.Status == "ACCEPTED").Select(r => r.RecipientId))
                .Distinct().ToList());
            var addressIds = rows.Select(r => r.AddressId).OfType<int>().Distinct().ToList();
            var selectedAddresses = db.Addresses.Where(a => addressIds.Contains(a.AddressId)).ToDictionary(a => a.AddressId);
            var scheduleItems = rows.Select(r => new { r.SubscriptionId, r.ServiceDate }).Distinct().ToList();
            var subscriptionIds = scheduleItems.Select(item => item.SubscriptionId).Distinct().ToList();
            var dates = scheduleItems.Select(item => item.ServiceDate).Distinct().ToList();
            var quantities = db.Attendances.Where(a => subscriptionIds.Contains(a.SubscriptionId) && dates.Contains(a.AttendanceDate))
                .Select(a => new { a.SubscriptionId, a.AttendanceDate, a.Quantity })
                .ToDictionary(a => (a.SubscriptionId, a.AttendanceDate), a => a.Quantity);

            return Ok(rows.Select(r =>
            {
                var day = r.ServiceDate.ToString("ddd", CultureInfo.InvariantCulture);
                var group = ScheduleLogic.GroupsFromJson(r.GroupsJson).FirstOrDefault(g => g.Days.Contains(day));
                var address = r.AddressId is int addressId ? selectedAddresses.GetValueOrDefault(addressId) : null;
                return new
                {
                    r.DecisionId, r.OosId, r.SubscriptionId, r.ServiceDate, r.CreatedAt, r.RespondedAt, r.Status,
                    r.SenderId, r.SenderRole, r.SenderName, r.RecipientId, r.RecipientName, r.ProviderUserId,
                    r.ServiceName, r.ProviderName, r.ResidentName, r.ProductDetails,
                    ResidentAddress = Helpers.JoinAddress(address ?? addresses.GetValueOrDefault(r.ResidentId)),
                    RecipientAddress = r.SenderRole == "RESIDENT" && r.Status == "ACCEPTED"
                        ? Helpers.JoinAddress(addresses.GetValueOrDefault(r.RecipientId)) : null,
                    VisitTime = group?.From ?? r.VisitTime,
                    VisitEndTime = group?.To ?? r.VisitEndTime,
                    Items = group?.Items,
                    Quantity = quantities.GetValueOrDefault((r.SubscriptionId, r.ServiceDate))
                };
            }).ToList());
        }

        [HttpPut("coverage/{decisionId:int}")]
        public IActionResult UpdateCoverage(int decisionId, [FromBody] CoverageResponse request) =>
            ApplyCoverageResponse(new[] { decisionId }, request);

        [HttpPut("coverage/batch")]
        public IActionResult UpdateCoverageBatch([FromBody] CoverageBatchResponse request) =>
            ApplyCoverageResponse(request.DecisionIds?.Distinct().ToArray() ?? Array.Empty<int>(), request);

        private IActionResult ApplyCoverageResponse(int[] decisionIds, CoverageResponse request)
        {
            if (request.Status is not ("ACCEPTED" or "REJECTED" or "CANCELLED"))
                return BadRequest(new { message = "Choose Accept, Reject or Cancel." });

            if (decisionIds.Length == 0)
                return BadRequest(new { message = "Select a coverage request." });

            using var transaction = db.Database.BeginTransaction();
            var cancelling = request.Status == "CANCELLED";
            var items = (from d in db.OutOfStationDecisions
                         join o in db.OutOfStations on d.OosId equals o.OosId
                         where decisionIds.Contains(d.DecisionId) && d.CoverageStatus != null
                            && (cancelling ? o.UserId : d.RecipientUserId) == request.UserId
                         select new { d.OosId, SenderId = o.UserId, o.UserRole, d.RecipientUserId, d.ServiceDate, d.SubscriptionId }).ToList();
            if (items.Count != decisionIds.Length)
                return NotFound(new { message = "Coverage request not found." });

            var item = items[0];
            if (items.Any(row => row.OosId != item.OosId || row.RecipientUserId != item.RecipientUserId || row.ServiceDate != item.ServiceDate))
                return BadRequest(new { message = "Choose services from the same out-of-station request and date." });

            AddressEntity? deliveryAddress = null;
            if (item.UserRole == "RESIDENT" && request.Status == "ACCEPTED")
            {
                deliveryAddress = Helpers.LatestAddress(db, request.UserId);
                if (deliveryAddress == null || (deliveryAddress.Latitude == 0 && deliveryAddress.Longitude == 0))
                    return BadRequest(new { message = "Save your delivery location before accepting this request." });
            }

            var now = DateTime.Now;
            // Older resident assignments were marked accepted without a recipient response.
            var updated = db.OutOfStationDecisions.Where(d => decisionIds.Contains(d.DecisionId) &&
                    (d.CoverageStatus == "PENDING" || (item.UserRole == "RESIDENT" && d.CoverageStatus == "ACCEPTED" && d.RespondedAt == null)) &&
                    db.OutOfStations.Any(o => o.OosId == d.OosId && o.Status == "ACTIVE"))
                .ExecuteUpdate(set => set.SetProperty(d => d.CoverageStatus, request.Status)
                                         .SetProperty(d => d.RespondedAt, now));
            if (updated != decisionIds.Length)
                return Conflict(new { message = "This request can no longer be updated." });

            var notifyUserId = cancelling ? item.RecipientUserId : item.SenderId;
            if (notifyUserId.HasValue)
            {
                var actorName = db.Users.Where(u => u.UserId == request.UserId)
                    .Select(u => u.UserName).FirstOrDefault() ?? "The other user";
                var outcome = request.Status switch
                {
                    "ACCEPTED" => "Accepted",
                    "REJECTED" => "Declined",
                    _ => "Cancelled"
                };
                var subject = cancelling ? "the Out of Station request" : "your Out of Station request";
                Helpers.AddNotification(db, notifyUserId.Value, $"Out of Station Request {outcome}",
                    $"{actorName} has {outcome.ToLowerInvariant()} {subject} for {item.ServiceDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}.",
                    "COVERAGE");

                if (deliveryAddress != null)
                {
                    var subscriptionIds = items.Select(row => row.SubscriptionId).Distinct().ToList();
                    var providerIds = (from s in db.Subscriptions
                                       join provider in db.ServiceProviders on s.ProviderId equals provider.ProviderId
                                       where subscriptionIds.Contains(s.SubscriptionId) && s.Status == "ACTIVE"
                                       select provider.UserId).Distinct().ToList();
                    var address = Helpers.JoinAddress(deliveryAddress);
                    foreach (var providerId in providerIds)
                    {
                        Helpers.AddNotification(db, providerId, "Delivery Location Updated",
                            $"On {item.ServiceDate:d MMM yyyy}, deliver to {actorName} at {address}. See My Schedule for the updated stop.", "ALTERNATE");
                    }
                }
            }
            db.SaveChanges();
            transaction.Commit();
            return Ok(new { status = request.Status });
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
                        myName + " is out of station. " + detail, "ALTERNATE");
                }
            }
            else if (userRole.ToUpper() == "PROVIDER")
            {
                // Provider chutti par: uske har ACTIVE resident ko batao
                string detail = alt != null
                    ? "Covered by coworker " + alt.Name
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

    public class CoverageResponse
    {
        public int UserId { get; set; }
        public string Status { get; set; } = "";
    }

    public class CoverageBatchResponse : CoverageResponse
    {
        public List<int>? DecisionIds { get; set; }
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

