using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    // /alternates  -  padosi / family / colleague jo delivery receive kar sakte hain
    [ApiController]
    [Route("api/my/alternate")]
    [Route("api/alternate")]
    [Route("api/my/alternates")]
    [Route("api/alternates")]
    public class AlternateController : ControllerBase
    {
        private readonly AppDbContext db;

        public AlternateController(AppDbContext context)
        {
            db = context;
        }

        // GET /alternates/user/1   -> user ke saare alternates, naya sab se pehle
        [HttpGet("user/{userId}")]
        public IActionResult GetByUser(int userId)
        {
            try
            {
                var list = db.Alternates
                    .Where(a => a.UserId == userId)
                    // An accepted invitation with only one linked row was removed by an older client.
                    .Where(a => a.LinkedUserId == null ||
                        db.Alternates.Any(other => other.UserId == a.LinkedUserId && other.LinkedUserId == a.UserId) ||
                        !db.AlternateInvitations.Any(i => i.Status == "ACCEPTED" &&
                            ((i.RequesterId == a.UserId && i.InviteeId == a.LinkedUserId) ||
                             (i.InviteeId == a.UserId && i.RequesterId == a.LinkedUserId))))
                    .OrderByDescending(a => a.AlternateId)
                    .Select(a => new
                    {
                        a.AlternateId,
                        a.UserId,
                        a.LinkedUserId,
                        a.UserRole,
                        a.Name,
                        a.Phone,
                        a.Address,
                        a.LocationNote,
                        a.AlternateType,
                        a.Status,
                        a.CreatedAt
                    })
                    .ToList();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /alternates?userId=1&userRole=RESIDENT&name=Ali&phone=0300...&alternateType=NEIGHBOUR
        [HttpPost]
        public IActionResult Create(
            int userId,
            string userRole,
            string name,
            string phone,
            string? address = null,
            string? locationNote = null,
            string alternateType = "NEIGHBOUR")
        {
            try
            {
                var alternate = new AlternateEntity
                {
                    UserId = userId,
                    UserRole = userRole,
                    Name = name,
                    Phone = phone,
                    Address = address,
                    LocationNote = locationNote,
                    AlternateType = alternateType,
                    Status = "ACTIVE"
                };

                db.Alternates.Add(alternate);
                db.SaveChanges();

                return Ok(new { message = "Alternate added successfully!", alternateId = alternate.AlternateId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /alternates/1?userId=1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id, int userId)
        {
            try
            {
                var ownedAlternate = db.Alternates.Where(a => a.AlternateId == id && a.UserId == userId);
                var alternate = ownedAlternate.AsNoTracking().FirstOrDefault();

                if (alternate?.LinkedUserId is int otherUserId)
                {
                    using var transaction = db.Database.BeginTransaction();
                    Helpers.LockAlternatePair(db, userId, otherUserId);
                    if (ownedAlternate.Any(a => a.LinkedUserId == otherUserId))
                    {
                        Helpers.AlternateInvitationsForPair(db, userId, otherUserId)
                            .Where(i => i.Status == "ACCEPTED" || i.Status == "PENDING")
                            .ExecuteUpdate(set => set.SetProperty(i => i.Status, "CANCELLED")
                                                     .SetProperty(i => i.RespondedAt, DateTime.Now));
                        Helpers.LinkedAlternatesForPair(db, userId, otherUserId).ExecuteDelete();
                    }
                    transaction.Commit();
                }
                else if (alternate != null)
                {
                    ownedAlternate.Where(a => a.LinkedUserId == null).ExecuteDelete();
                }

                return Ok(new { message = "Alternate removed successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /alternates/1/status?status=ACTIVE
        [HttpPut("{id}/status")]
        public IActionResult UpdateStatus(int id, string status = "ACTIVE")
        {
            try
            {
                var alternate = db.Alternates
                    .Where(a => a.AlternateId == id)
                    .FirstOrDefault();

                if (alternate != null)
                {
                    alternate.Status = status;
                    db.SaveChanges();
                }

                return Ok(new { message = "Alternate status updated", status });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

    }
}

