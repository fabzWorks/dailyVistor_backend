// Notification load, read mark aur dismiss karne ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: NotificationController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 🔔 NOTIFICATION CONTROLLER (/api/notifications)
    // Endpoints for in-app push alerts
    [ApiController]
    [Route("api/[controller]")]
    public partial class NotificationController : ControllerBase
    {

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER
        private readonly AppDbContext _context;

        public NotificationController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER

        // 📌 WHAT THIS ENDPOINT DOES: Returns all notifications for a user.
        // 🔗 ROUTE: GET /api/notifications/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of notifications with title, message, and read status.
        // 📱 USED IN SCREEN: Resident Notifications (ResidentNotificationsView) & Visitor Notifications (VisitorNotificationsView) & Home Bell Badge
        // SEARCH ID: NOTIFICATION_LIST
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var notifs = await _context.Notifications.Where(n => n.UserId == userId)
                .OrderByDescending(n => n.NotificationId)
                .ToListAsync();
            return Ok(notifs);
        }
        // SEARCH ID: NOTIFICATION_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Sends a new notification.
        // 🔗 ROUTE: POST /api/notifications
        // 📥 INPUTS: userId, title, message, type.
        // 💾 SAVES: Writes to Notification table.
        // 📤 RETURNS: The new notificationId.
        // 📱 USED IN SCREEN: In-App Alerts (Proximity, Arrival, Alternate Request, Out of Station)
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE
        [HttpPost]
        public async Task<IActionResult> Create(int userId, string title, string message, string type = "VISIT")
        {
            int notifId = await InsertNotification(userId, title, message, type);
            return Ok(new { message = "Notification sent", notificationId = notifId });
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME
        [HttpPost("send-to-name")]
        public async Task<IActionResult> SendToName(string userName, string title, string message, string type = "VISIT")
        {
            int? userId = await _context.Users
                .Where(user => user.UserName == userName || EF.Functions.Like(user.UserName, "%" + userName + "%"))
                .OrderBy(user => user.UserId)
                .Select(user => (int?)user.UserId)
                .FirstOrDefaultAsync();

            int notifId = userId.HasValue ? await InsertNotification(userId.Value, title, message, type) : 0;
            return Ok(new { message = "Notification sent", notificationId = notifId });
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME

        // 📌 WHAT THIS ENDPOINT DOES: Marks a notification as read (turns off unread badge).
        // 🔗 ROUTE: PUT /api/notifications/1/read?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Updates is_read = 1 in Notification table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Resident Notifications & Visitor Notifications (Mark Read on Open)
        // SEARCH ID: NOTIFICATION_READ
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id, int userId)
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
            return Ok(new { message = "Marked as read" });
        }
        // SEARCH ID: NOTIFICATION_READ

        // 📌 WHAT THIS ENDPOINT DOES: Deletes or dismisses a notification.
        // 🔗 ROUTE: DELETE /api/notifications/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Deletes from Notification table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Resident Notifications & Visitor Notifications (Dismiss Notification)
        // SEARCH ID: NOTIFICATION_DISMISS
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteDeleteAsync();
            return Ok(new { message = "Notification dismissed" });
        }
        // SEARCH ID: NOTIFICATION_DISMISS

        // 📌 WHAT THIS FUNCTION DOES: Creates a new in-app notification.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The recipient user (Resident or Provider).
        //    - title: Alert title (e.g., "Visitor Approaching! 🚚" or "Alternate Request").
        //    - message: Alert text (e.g., "Ali is within 200m of your flat.").
        //    - type: 'REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT'.
        // 💾 WHAT IT SAVES: Inserts a new unread row (is_read = 0) into Notification table.
        // 📤 WHAT IT RETURNS: The newly generated notification_id.
        private static string NormalizeNotificationType(string? type)
        {
            if (string.IsNullOrWhiteSpace(type)) return "VISIT";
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

        // 📱 USED IN SCREEN: In-App Alerts (Proximity, Arrival, Alternate Request, Out of Station)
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
