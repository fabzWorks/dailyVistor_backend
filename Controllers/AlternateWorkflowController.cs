using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    // /alternate-workflow  -  qareebi log dhoondo, "alternate" banne ki invitation bhejo / qabool karo
    [ApiController]
    [Route("api/my/alternate-workflow")]
    [Route("api/alternate-workflow")]
    public class AlternateWorkflowController : ControllerBase
    {
        private readonly AppDbContext db;
        private const string SearchRadiusError = "Search radius must be between 0.01 and 500 km.";

        private static bool ValidSearchRadius(double radiusKm) => radiusKm >= 0.01 && radiusKm <= 500;

        public AlternateWorkflowController(AppDbContext context)
        {
            db = context;
        }

        // ------------------------------------------------------------------------------------
        // GET /alternate-workflow/nearby-providers/1   -> provider ke qareeb doosre providers
        // ------------------------------------------------------------------------------------
        [HttpGet("nearby-providers/{userId:int}")]
        public IActionResult NearbyProviders(int userId, [FromQuery] double? radiusKm = null)
        {
            if (radiusKm.HasValue && !ValidSearchRadius(radiusKm.Value))
                return BadRequest(new { message = SearchRadiusError });

            try
            {
                return Ok(Helpers.NearbyProvidersForAlternate(db, userId, radiusKm));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /alternate-workflow/nearby/1?radiusKm=5   -> residents within the selected radius
        // ------------------------------------------------------------------------------------
        [HttpGet("nearby/{userId:int}")]
        public IActionResult Nearby(int userId, [FromQuery] double radiusKm = 5)
        {
            if (!ValidSearchRadius(radiusKm))
                return BadRequest(new { message = SearchRadiusError });

            try
            {
                var myAddress = Helpers.LatestAddress(db, userId);

                if (myAddress == null || (myAddress.Latitude == 0 && myAddress.Longitude == 0))
                {
                    return Ok(new List<object>());
                }

                var residents = db.Users
                    .Where(u => u.Role == "RESIDENT" && u.UserId != userId)
                    .Select(u => new
                    {
                        u.UserId,
                        u.UserName,
                        u.ContactNo
                    })
                    .ToList();

                var addresses = Helpers.LatestAddresses(db, residents.Select(r => r.UserId).ToList());
                var invitations = Helpers.CurrentAlternateInvitations(db).Where(i => i.RequesterId == userId).ToList();

                var list = new List<NearbyResident>();

                foreach (var resident in residents)
                {
                    if (!addresses.TryGetValue(resident.UserId, out var address) || (address.Latitude == 0 && address.Longitude == 0))
                    {
                        continue;
                    }

                    double distance = Helpers.DistanceKm(
                        (double)myAddress.Latitude, (double)myAddress.Longitude,
                        (double)address.Latitude, (double)address.Longitude);

                    if (distance > radiusKm)
                    {
                        continue;
                    }

                    var invitation = invitations.FirstOrDefault(i => i.InviteeId == resident.UserId);

                    list.Add(new NearbyResident
                    {
                        UserId = resident.UserId,
                        Name = resident.UserName,
                        Phone = resident.ContactNo,
                        Address = Helpers.JoinAddress(address),
                        InvitationStatus = invitation?.Status,
                        DistanceKm = Math.Round(distance, 2)
                    });
                }

                return Ok(list.OrderBy(r => r.DistanceKm).Take(50).ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // POST /alternate-workflow/invitations
        // body: { "requesterId": 1, "inviteeId": 2 }
        // ------------------------------------------------------------------------------------
        [HttpPost("invitations")]
        public IActionResult Invite([FromBody] InviteRequest request)
        {
            if (request.RadiusKm.HasValue && !ValidSearchRadius(request.RadiusKm.Value))
                return BadRequest(new { message = SearchRadiusError });

            if (request.RequesterId == request.InviteeId)
            {
                return BadRequest(new { message = "You cannot invite yourself." });
            }

            try
            {
                // 1. Dono registered hon aur dono ka role ek jaisa ho
                using var transaction = db.Database.BeginTransaction();
                var users = Helpers.LockAlternatePair(db, request.RequesterId, request.InviteeId);

                var roles = users.Select(u => u.Role).Distinct().ToList();

                if (users.Count != 2 || roles.Count != 1)
                {
                    return BadRequest(new { message = "Both accounts must be registered users with the same role (resident-resident or provider-provider)." });
                }

                if (roles[0] == "PROVIDER")
                {
                    var nearby = Helpers.NearbyProvidersForAlternate(db, request.RequesterId, request.RadiusKm, request.InviteeId);

                    if (nearby.Count == 0)
                    {
                        return BadRequest(new { message = "This provider needs a saved location within your search radius." });
                    }
                }
                else if (request.RadiusKm is double radiusKm)
                {
                    var address = Helpers.LatestAddress(db, request.RequesterId);
                    var candidate = Helpers.LatestAddress(db, request.InviteeId);
                    if (address == null || candidate == null || (address.Latitude == 0 && address.Longitude == 0) ||
                        (candidate.Latitude == 0 && candidate.Longitude == 0) ||
                        Helpers.DistanceKm((double)address.Latitude, (double)address.Longitude,
                            (double)candidate.Latitude, (double)candidate.Longitude) > radiusKm)
                    {
                        return BadRequest(new { message = "This resident needs a saved location within your search radius." });
                    }
                }

                // 3. Invitation banao. Pehle se ho aur REJECTED thi to dobara PENDING
                var pairInvitations = Helpers.AlternateInvitationsForPair(db, request.RequesterId, request.InviteeId);
                var pair = pairInvitations.ToList();
                var acceptedIds = pair.Where(i => i.Status == "ACCEPTED").Select(i => i.InvitationId).ToArray();
                if (acceptedIds.Length > 0 &&
                    Helpers.CurrentAlternateInvitations(db).Any(i => acceptedIds.Contains(i.InvitationId)))
                    return Conflict(new { message = "You are already connected." });

                var pending = pair.FirstOrDefault(i => i.Status == "PENDING");
                if (pending != null)
                {
                    if (pending.RequesterId != request.RequesterId)
                        return Conflict(new { message = "This person already sent you a request. Open Notifications to respond." });
                    return Ok(new { invitationId = pending.InvitationId, status = pending.Status });
                }

                var invitation = pair.FirstOrDefault(i => i.RequesterId == request.RequesterId);
                if (acceptedIds.Length > 0)
                {
                    // Older removals could leave one side of the connection behind.
                    Helpers.LinkedAlternatesForPair(db, request.RequesterId, request.InviteeId).ExecuteDelete();
                    foreach (var oldInvitation in pair.Where(i => i.Status == "ACCEPTED" && i != invitation))
                    {
                        oldInvitation.Status = "CANCELLED";
                        oldInvitation.RespondedAt = DateTime.Now;
                    }
                }
                if (invitation != null)
                {
                    db.AlternateInvitations.Remove(invitation);
                    db.SaveChanges();
                }
                invitation = new AlternateInvitationEntity
                {
                    RequesterId = request.RequesterId,
                    InviteeId = request.InviteeId,
                    Status = "PENDING"
                };
                db.AlternateInvitations.Add(invitation);

                db.SaveChanges();
                transaction.Commit();

                return Ok(new { invitationId = invitation.InvitationId, status = "PENDING" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /alternate-workflow/invitations/1   -> jo invitations user ne bheji ya jo usko aayin
        // ------------------------------------------------------------------------------------
        [HttpGet("invitations/{userId:int}")]
        public IActionResult Invitations(int userId)
        {
            try
            {
                // AlternateInvitation + User (bhejne wale ka naam/phone)
                var list = (from i in Helpers.CurrentAlternateInvitations(db)
                            join u in db.Users on i.RequesterId equals u.UserId
                            join recipient in db.Users on i.InviteeId equals recipient.UserId
                            where i.InviteeId == userId || i.RequesterId == userId
                            orderby i.CreatedAt descending
                            select new
                            {
                                InvitationId = i.InvitationId,
                                RequesterId = i.RequesterId,
                                InviteeId = i.InviteeId,
                                Status = i.Status,
                                CreatedAt = i.CreatedAt,
                                RequesterName = u.UserName,
                                RequesterPhone = u.ContactNo,
                                InviteeName = recipient.UserName,
                                i.RespondedAt
                            }).ToList();

                var requesterIds = list
                    .Where(i => i.InviteeId == userId && i.Status == "PENDING")
                    .Select(i => i.RequesterId).Distinct().ToList();
                var locations = Helpers.LatestAddresses(db, requesterIds);

                return Ok(list.Select(i =>
                {
                    var address = i.InviteeId == userId && i.Status == "PENDING"
                        ? locations.GetValueOrDefault(i.RequesterId)
                        : null;
                    var locality = string.Join(", ", new[] { address?.Area, address?.City }
                        .Where(part => !string.IsNullOrWhiteSpace(part)).Distinct(StringComparer.OrdinalIgnoreCase));
                    return new
                    {
                        i.InvitationId, i.RequesterId, i.InviteeId, i.Status, i.CreatedAt, i.RespondedAt,
                        i.RequesterName, i.RequesterPhone, i.InviteeName,
                        RequesterLocation = string.IsNullOrEmpty(locality) ? null : locality
                    };
                }).ToList());
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // PUT /alternate-workflow/invitations/5/respond
        // body: { "userId": 2, "status": "ACCEPTED" }   (ya "REJECTED")
        // ------------------------------------------------------------------------------------
        [HttpPut("invitations/{id:int}/respond")]
        public IActionResult Respond(int id, [FromBody] InvitationResponseRequest request)
        {
            if (request.Status != "ACCEPTED" && request.Status != "REJECTED")
            {
                return BadRequest(new { message = "Status must be ACCEPTED or REJECTED." });
            }

            try
            {
                using var transaction = db.Database.BeginTransaction();
                var invitation = db.AlternateInvitations
                    .Where(i => i.InvitationId == id && i.InviteeId == request.UserId)
                    .AsNoTracking()
                    .FirstOrDefault();

                if (invitation == null)
                {
                    return NotFound(new { message = "Invitation not found." });
                }

                Helpers.LockAlternatePair(db, invitation.RequesterId, invitation.InviteeId);
                var updated = db.AlternateInvitations.Where(i => i.InvitationId == id && i.Status == "PENDING")
                    .ExecuteUpdate(set => set.SetProperty(i => i.Status, request.Status)
                                             .SetProperty(i => i.RespondedAt, DateTime.Now));
                if (updated == 0)
                {
                    return Conflict(new { message = "This invitation is no longer pending." });
                }

                // Qabool ho gayi: dono ek doosre ki "alternates" list mein aa jate hain
                if (request.Status == "ACCEPTED")
                {
                    db.AlternateInvitations.Where(i => i.RequesterId == invitation.InviteeId &&
                        i.InviteeId == invitation.RequesterId && i.Status == "PENDING")
                        .ExecuteUpdate(set => set.SetProperty(i => i.Status, "CANCELLED")
                                                 .SetProperty(i => i.RespondedAt, DateTime.Now));
                    AddAlternateIfMissing(db, invitation.RequesterId, invitation.InviteeId);
                    AddAlternateIfMissing(db, invitation.InviteeId, invitation.RequesterId);
                }

                // Bhejne wale ko jawab ki notification
                string? inviteeName = db.Users
                    .Where(u => u.UserId == invitation.InviteeId)
                    .Select(u => u.UserName)
                    .FirstOrDefault();

                Helpers.AddNotification(db, invitation.RequesterId, "Alternate invitation update",
                    inviteeName + " " + request.Status.ToLower() + " your alternate invitation.", "ALTERNATE");

                db.SaveChanges();   // sab kuch ek saath save (ya kuch bhi nahi)
                transaction.Commit();

                string message = request.Status == "ACCEPTED"
                    ? "Invitation accepted. Both users are now alternates."
                    : "Invitation rejected.";

                return Ok(new { message, status = request.Status });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPut("invitations/{id:int}/cancel")]
        public IActionResult Cancel(int id, int userId)
        {
            var invitation = db.AlternateInvitations.Where(i => i.InvitationId == id && i.RequesterId == userId);
            var updated = invitation.Where(i => i.Status == "PENDING")
                .ExecuteUpdate(set => set.SetProperty(i => i.Status, "CANCELLED")
                                         .SetProperty(i => i.RespondedAt, DateTime.Now));
            if (updated > 0) return Ok(new { status = "CANCELLED" });
            if (!invitation.Any()) return NotFound(new { message = "Invitation not found." });
            return Conflict(new { message = "This invitation is no longer pending." });
        }

        // ------------------------------------------------------------------------------------
        // ownerId ki alternates list mein otherId ko jodta hai (pehle se ho to kuch nahi karta)
        // ------------------------------------------------------------------------------------
        private static void AddAlternateIfMissing(AppDbContext db, int ownerId, int otherId)
        {
            var other = db.Users
                .Where(u => u.UserId == otherId)
                .Select(u => new
                {
                    u.UserName,
                    u.ContactNo,
                    u.Role
                })
                .FirstOrDefault();

            if (other == null)
            {
                return;
            }

            string phone = other.ContactNo ?? "";

            var existing = db.Alternates.Where(a => a.UserId == ownerId &&
                (a.LinkedUserId == otherId || (a.LinkedUserId == null && a.Name == other.UserName && a.Phone == phone)))
                .OrderByDescending(a => a.LinkedUserId != null).FirstOrDefault();
            if (existing != null)
            {
                existing.LinkedUserId = otherId;
                existing.Status = "ACTIVE";
                return;
            }

            // Doosre ka address (text) aur agar wo provider hai to uski service ka naam
            string address = Helpers.JoinAddress(Helpers.LatestAddress(db, otherId));
            if (address.Length > 255)
            {
                address = address.Substring(0, 255);
            }

            string? serviceName = (from sp in db.ServiceProviders
                                   join s in db.Services on sp.ServiceId equals s.ServiceId
                                   where sp.UserId == otherId
                                   select s.ServiceName).FirstOrDefault();

            if (serviceName != null && serviceName.Length > 100)
            {
                serviceName = serviceName.Substring(0, 100);
            }

            db.Alternates.Add(new AlternateEntity
            {
                UserId = ownerId,
                LinkedUserId = otherId,
                UserRole = other.Role,
                Name = other.UserName,
                Phone = phone,
                Address = address,
                LocationNote = serviceName,
                AlternateType = other.Role == "PROVIDER" ? "COLLEAGUE" : "NEIGHBOUR",
                Status = "ACTIVE"
            });
        }
    }

    // ---- JSON jo is controller mein aata hai ----
    public class InviteRequest
    {
        public int RequesterId { get; set; }
        public int InviteeId { get; set; }
        public double? RadiusKm { get; set; }
    }

    public class InvitationResponseRequest
    {
        public int UserId { get; set; }
        public string Status { get; set; } = "";
    }

    // Ek qareebi resident ki details
    public class NearbyResident
    {
        public int UserId { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string Address { get; set; } = "";
        public string? InvitationStatus { get; set; }
        public double DistanceKm { get; set; }
    }
}

