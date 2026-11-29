using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /alternate-workflow  -  qareebi log dhoondo, "alternate" banne ki invitation bhejo / qabool karo
    [ApiController]
    [Route("api/my/alternate-workflow")]
    [Route("api/alternate-workflow")]
    public class AlternateWorkflowController : ControllerBase
    {
        private readonly AppDbContext db;

        public AlternateWorkflowController(AppDbContext context)
        {
            db = context;
        }

        // ------------------------------------------------------------------------------------
        // GET /alternate-workflow/nearby-providers/1   -> provider ke qareeb doosre providers
        // ------------------------------------------------------------------------------------
        [HttpGet("nearby-providers/{userId:int}")]
        public IActionResult NearbyProviders(int userId)
        {
            try
            {
                return Ok(Helpers.NearbyProvidersForAlternate(db, userId));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ------------------------------------------------------------------------------------
        // GET /alternate-workflow/nearby/1?radiusKm=5   -> resident ke shehar ke doosre residents (radius ke andar)
        // ------------------------------------------------------------------------------------
        [HttpGet("nearby/{userId:int}")]
        public IActionResult Nearby(int userId, [FromQuery] double radiusKm = 5)
        {
            try
            {
                var myAddress = Helpers.LatestAddress(db, userId);

                if (myAddress == null || myAddress.City == null)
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
                var invitations = db.AlternateInvitations.Where(i => i.RequesterId == userId).ToList();

                var list = new List<NearbyResident>();

                foreach (var resident in residents)
                {
                    if (!addresses.TryGetValue(resident.UserId, out var address))
                    {
                        continue;
                    }

                    // sirf apne hi shehar ke log
                    if (!string.Equals(address.City, myAddress.City, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    double distance = Math.Round(Helpers.DistanceKm(
                        (double)myAddress.Latitude, (double)myAddress.Longitude,
                        (double)address.Latitude, (double)address.Longitude), 2);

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
                        DistanceKm = distance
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
            if (request.RequesterId == request.InviteeId)
            {
                return BadRequest(new { message = "You cannot invite yourself." });
            }

            try
            {
                // 1. Dono registered hon aur dono ka role ek jaisa ho
                var users = db.Users
                    .Where(u => u.UserId == request.RequesterId || u.UserId == request.InviteeId)
                    .Select(u => new
                    {
                        u.UserId,
                        u.UserName,
                        u.Role
                    })
                    .ToList();

                var roles = users.Select(u => u.Role).Distinct().ToList();

                if (users.Count != 2 || roles.Count != 1)
                {
                    return BadRequest(new { message = "Both accounts must be registered users with the same role (resident-resident or provider-provider)." });
                }

                // 2. Provider ho to doosra provider radius ke andar hona chahiye
                if (roles[0] == "PROVIDER")
                {
                    var nearby = Helpers.NearbyProvidersForAlternate(db, request.RequesterId);

                    if (!nearby.Any(p => p.UserId == request.InviteeId))
                    {
                        return BadRequest(new { message = "This provider is outside your service radius." });
                    }
                }

                // 3. Invitation banao. Pehle se ho aur REJECTED thi to dobara PENDING
                var invitation = db.AlternateInvitations
                    .Where(i => i.RequesterId == request.RequesterId && i.InviteeId == request.InviteeId)
                    .FirstOrDefault();

                if (invitation == null)
                {
                    invitation = new AlternateInvitationEntity
                    {
                        RequesterId = request.RequesterId,
                        InviteeId = request.InviteeId,
                        Status = "PENDING"
                    };
                    db.AlternateInvitations.Add(invitation);
                }
                else
                {
                    if (invitation.Status == "REJECTED")
                    {
                        invitation.Status = "PENDING";
                    }
                    invitation.CreatedAt = DateTime.Now;
                }

                // 4. Jisko bulaya usay notification
                var requester = users.First(u => u.UserId == request.RequesterId);
                Helpers.AddNotification(db, request.InviteeId, "Alternate invitation",
                    requester.UserName + " wants you to be their trusted alternate.", "ALTERNATE");

                db.SaveChanges();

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
                var list = (from i in db.AlternateInvitations
                            join u in db.Users on i.RequesterId equals u.UserId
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
                                RequesterPhone = u.ContactNo
                            }).ToList();

                return Ok(list);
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
                // Invitation usi ki honi chahiye jisko bheji gayi
                var invitation = db.AlternateInvitations
                    .Where(i => i.InvitationId == id && i.InviteeId == request.UserId)
                    .FirstOrDefault();

                if (invitation == null)
                {
                    return NotFound(new { message = "Invitation not found." });
                }

                if (invitation.Status != "PENDING")
                {
                    return BadRequest(new { message = "This invitation has already been answered." });
                }

                invitation.Status = request.Status;
                invitation.RespondedAt = DateTime.Now;

                // Qabool ho gayi: dono ek doosre ki "alternates" list mein aa jate hain
                if (request.Status == "ACCEPTED")
                {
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

            bool alreadyThere = db.Alternates.Any(a => a.UserId == ownerId && a.Name == other.UserName && a.Phone == phone);

            if (alreadyThere)
            {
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

