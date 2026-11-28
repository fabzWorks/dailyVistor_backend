using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🔔 NOTIFICATION CONTROLLER (/api/notifications)
    // Endpoints for in-app push alerts
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/notifications")]
    public class NotificationController : ControllerBase
    {
        private readonly NotificationRepository _notifRepo;

        public NotificationController(NotificationRepository notifRepo)
        {
            _notifRepo = notifRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns all notifications for a user.
        // 🔗 ROUTE: GET /api/notifications/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of notifications with title, message, and read status.
        // ========================================================================
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var notifs = await _notifRepo.GetByUser(userId);
            return Ok(notifs);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Sends a new notification.
        // 🔗 ROUTE: POST /api/notifications
        // 📥 INPUTS: userId, title, message, type.
        // 💾 SAVES: Writes to Notification table.
        // 📤 RETURNS: The new notificationId.
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(int userId, string title, string message, string type = "VISIT")
        {
            int notifId = await _notifRepo.Create(userId, title, message, type);
            return Ok(new { message = "Notification sent", notificationId = notifId });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Marks a notification as read (turns off unread badge).
        // 🔗 ROUTE: PUT /api/notifications/1/read?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Updates is_read = 1 in Notification table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id, int userId)
        {
            await _notifRepo.MarkAsRead(id, userId);
            return Ok(new { message = "Marked as read" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Deletes or dismisses a notification.
        // 🔗 ROUTE: DELETE /api/notifications/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Deletes from Notification table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
            await _notifRepo.Delete(id, userId);
            return Ok(new { message = "Notification dismissed" });
        }
    }
}
