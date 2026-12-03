using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /notifications  -  app ke andar ke alerts (request, arrival, payment...)
    [ApiController]
    [Route("api/my/notification")]
    [Route("api/notification")]
    [Route("api/my/notifications")]
    [Route("api/notifications")]
    public class NotificationController : ControllerBase
    {
        private readonly AppDbContext db;

        public NotificationController(AppDbContext context)
        {
            db = context;
        }

        private IQueryable<NotificationEntity> UserAlerts(int userId)
        {
            // Incoming requests have their own cards. Hide legacy copies of those cards.
            return db.Notifications.Where(n => n.UserId == userId &&
                !(n.Type == "ALTERNATE" && n.Title == "Alternate invitation") &&
                !(n.Type == "COVERAGE" && n.Title == "Coverage request received") &&
                !(n.Type == "REQUEST" && n.Title == "New Service Request"));
        }

        private static string DisplayTitle(string type, string title)
        {
            // Older service-request alerts stored an emoji suffix, sometimes misencoded.
            return (type, title) switch
            {
                ("REQUEST", "Service Request Accepted! \U0001F389" or "Service Request Accepted! \u00F0\u0178\u017D\u2030")
                    => "Service Request Accepted!",
                ("REQUEST", "Service Request Rejected \u274C" or "Service Request Rejected \u00E2\u009D\u0152")
                    => "Service Request Rejected",
                _ => title
            };
        }

        // GET /notifications/user/1   -> user ke saare alerts, naye sab se pehle
        [HttpGet("user/{userId}")]
        public IActionResult GetByUser(int userId)
        {
            try
            {
                var notifications = UserAlerts(userId)
                    .OrderByDescending(n => n.NotificationId)
                    .Select(n => new
                    {
                        n.NotificationId,
                        n.UserId,
                        Title = DisplayTitle(n.Type, n.Title),
                        n.Message,
                        n.Type,
                        n.IsRead,
                        n.CreatedAt
                    })
                    .ToList();

                return Ok(notifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // GET /api/my/notifications/user/1/unread-count
[HttpGet("user/{userId}/unread-count")]
public IActionResult UnreadCount(int userId)
{
    try
    {
        int count = UserAlerts(userId).Count(n => !n.IsRead);

        return Ok(new { userId, unreadCount = count });
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}

// PUT /api/my/notifications/user/1/read-all
[HttpPut("user/{userId}/read-all")]
public IActionResult ReadAll(int userId)
{
    try
    {
        var unread = UserAlerts(userId)
            .Where(n => !n.IsRead)
            .ToList();

        foreach (var n in unread)
        {
            n.IsRead = true;
        }

        db.SaveChanges();

        return Ok(new { message = "Sab notifications read ho gayin", updated = unread.Count });
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}

        // POST /notifications?userId=1&title=...&message=...&type=VISIT
        [HttpPost]
        public IActionResult Create(int userId, string title, string message, string type = "VISIT")
        {
            try
            {
                var notification = new NotificationEntity
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    IsRead = false
                };

                db.Notifications.Add(notification);
                db.SaveChanges();

                return Ok(new { message = "Notification sent", notificationId = notification.NotificationId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /notifications/1/read?userId=1   -> "read" kar do
        [HttpPut("{id}/read")]
        public IActionResult MarkAsRead(int id, int userId)
        {
            try
            {
                // id aur userId dono milne chahiye (doosre ka alert na chhoo sake)
                var notification = db.Notifications
                    .Where(n => n.NotificationId == id && n.UserId == userId)
                    .FirstOrDefault();

                if (notification != null)
                {
                    notification.IsRead = true;
                    db.SaveChanges();
                }

                return Ok(new { message = "Marked as read" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /notifications/1?userId=1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id, int userId)
        {
            try
            {
                var notification = db.Notifications
                    .Where(n => n.NotificationId == id && n.UserId == userId)
                    .FirstOrDefault();

                if (notification != null)
                {
                    db.Notifications.Remove(notification);
                    db.SaveChanges();
                }

                return Ok(new { message = "Notification dismissed" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

    }
}

