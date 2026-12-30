// Notification load, read mark aur dismiss karne ke API routes.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Endpoints for in-app push alerts
    [ApiController]
    [Route("api/[controller]")]
    public partial class NotificationController : ControllerBase
    {

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public NotificationController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER

        // SEARCH ID: NOTIFICATION_LIST
        // User ki notifications list karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/notification/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
        try
        {
            var notifs = await _context.Notifications.Where(n => n.UserId == userId)
                .OrderByDescending(n => n.NotificationId)
                .ToListAsync();
            return Ok(notifs);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: NOTIFICATION_LIST

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE
        // User ID se notification create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/notification
        public async Task<IActionResult> Create(int userId, string title, string message, string type = "VISIT")
        {
        try
        {
            int notifId = await InsertNotification(userId, title, message, type);
            return Ok(new { message = "Notification sent", notificationId = notifId });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME
        // Recipient name se user dhoond kar notification bhejta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/notification/send-to-name
        public async Task<IActionResult> SendToName(string userName, string title, string message, string type = "VISIT")
        {
        try
        {
            int? userId = await _context.Users
                .Where(user => user.UserName == userName || EF.Functions.Like(user.UserName, "%" + userName + "%"))
                .OrderBy(user => user.UserId)
                .Select(user => (int?)user.UserId)
                .FirstOrDefaultAsync();

            int notifId = userId.HasValue ? await InsertNotification(userId.Value, title, message, type) : 0;
            return Ok(new { message = "Notification sent", notificationId = notifId });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME

        // SEARCH ID: NOTIFICATION_READ
        // User ki notification read mark karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/notification/{id}/read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id, int userId)
        {
        try
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
            return Ok(new { message = "Marked as read" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: NOTIFICATION_READ

        // SEARCH ID: NOTIFICATION_DISMISS
        // User ki notification dismiss ya delete karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/notification/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
        try
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteDeleteAsync();
            return Ok(new { message = "Notification dismissed" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: NOTIFICATION_DISMISS

        // 📌 WHAT THIS FUNCTION DOES: Creates a new in-app notification.
        //    - userId: The recipient user (Resident or Provider).
        //    - title: Alert title (e.g., "Visitor Approaching! 🚚" or "Alternate Request").
        //    - message: Alert text (e.g., "Ali is within 200m of your flat.").
        //    - type: 'REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT'.
        // 💾 WHAT IT SAVES: Inserts a new unread row (is_read = 0) into Notification table.
        // 📤 WHAT IT RETURNS: The newly generated notification_id.
        // Notification type ko saved values ke saath match karta hai.
        // Endpoint: Backend helper.
        private static string NormalizeNotificationType(string? type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                return "VISIT";
            }
            string upper = type.Trim().ToUpperInvariant();
            return upper switch
            {
                "REQUEST" => "REQUEST",
                "VISIT" => "VISIT",
                "ARRIVAL" => "ARRIVAL",
                "COMPLETION" or "STATUS" => "COMPLETION",
                "ALTERNATE" => "ALTERNATE",
                "OUT_OF_STATION" or "OUTOFSTATION" => "OUT_OF_STATION",
                "PAYMENT" => "PAYMENT",
                _ => "VISIT"
            };
        }

        // User ke liye notification save karta hai.
        // Endpoint: Backend helper.
        internal async Task<int> InsertNotification(int userId, string title, string message, string type = "VISIT")
        {
            var notification = new Notification
            {
                UserId = userId, Title = title, Message = message, Type = NormalizeNotificationType(type)
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification.NotificationId;
        }
    }
}
