using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 🔔 NOTIFICATION REPOSITORY
    // Manages in-app alerts (requests, arrivals, alternates, and approvals)
    // ============================================================================
    public class NotificationRepository
    {
        private readonly SqlConnectionFactory _db;

        public NotificationRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Creates a new in-app notification.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The recipient user (Resident or Provider).
        //    - title: Alert title (e.g., "Visitor Approaching! 🚚" or "Alternate Request").
        //    - message: Alert text (e.g., "Ali is within 200m of your flat.").
        //    - type: 'REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT'.
        // 💾 WHAT IT SAVES: Inserts a new unread row (is_read = 0) into Notification table.
        // 📤 WHAT IT RETURNS: The newly generated notification_id.
        // ========================================================================
        public async Task<int> Create(int userId, string title, string message, string type = "VISIT")
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO Notification (user_id, title, message, type, is_read)
                VALUES (@userId, @title, @message, @type, 0);
                SELECT LAST_INSERT_ID();
            ";

            return await conn.ExecuteScalarAsync<int>(sql, new { userId, title, message, type });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all notifications for a specific user.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The ID of the user.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of notifications ordered by latest first.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByUser(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple basic SELECT query
            string sql = @"
                SELECT notification_id AS NotificationId, 
                       user_id AS UserId,
                       title AS Title, 
                       message AS Message, 
                       type AS Type,
                       is_read AS IsRead,
                       created_at AS CreatedAt
                FROM Notification
                WHERE user_id = @userId
                ORDER BY notification_id DESC;
            ";

            return await conn.QueryAsync(sql, new { userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Marks a notification as read.
        // 📥 INPUTS / PARAMETERS:
        //    - notificationId: The alert ID.
        //    - userId: ID of the user (security check).
        // 💾 WHAT IT SAVES: Updates is_read = 1 in the Notification table.
        // 📤 WHAT IT RETURNS: Number of rows updated (1).
        // ========================================================================
        public async Task<int> MarkAsRead(int notificationId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Notification SET is_read = 1 WHERE notification_id = @notificationId AND user_id = @userId;";
            return await conn.ExecuteAsync(sql, new { notificationId, userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Deletes or dismisses a notification.
        // 📥 INPUTS / PARAMETERS:
        //    - notificationId: The alert ID to delete.
        //    - userId: ID of the user (security check).
        // 💾 WHAT IT SAVES: Removes row from Notification table.
        // 📤 WHAT IT RETURNS: Number of rows deleted (1).
        // ========================================================================
        public async Task<int> Delete(int notificationId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "DELETE FROM Notification WHERE notification_id = @notificationId AND user_id = @userId;";
            return await conn.ExecuteAsync(sql, new { notificationId, userId });
        }
    }
}
