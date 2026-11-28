using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 🏖️ OUT OF STATION REPOSITORY
    // Manages vacation periods (Pause services or route to Alternate) & provider leave
    // ============================================================================
    public class OutOfStationRepository
    {
        private readonly SqlConnectionFactory _db;

        public OutOfStationRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Records a vacation or leave period.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The resident or provider going away.
        //    - userRole: 'RESIDENT' or 'PROVIDER'.
        //    - startDate: Start of vacation.
        //    - endDate: End of vacation.
        //    - action: 'PAUSE' (service paused) or 'ALTERNATE' (routed to neighbour/colleague).
        //    - alternateId: Optional ID of the alternate receiving delivery.
        // 💾 WHAT IT SAVES: Inserts a row into the OutOfStation table.
        // 📤 WHAT IT RETURNS: The newly created oos_id.
        // ========================================================================
        public async Task<int> Create(int userId, string userRole, DateTime startDate, DateTime endDate, string action, int? alternateId)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO OutOfStation (user_id, user_role, start_date, end_date, action, alternate_id, status)
                VALUES (@userId, @userRole, @startDate, @endDate, @action, @alternateId, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            int oosId = await conn.ExecuteScalarAsync<int>(sql, new { userId, userRole, startDate, endDate, action, alternateId });

            // Notify counterpart users
            try
            {
                if (userRole.ToUpper() == "RESIDENT")
                {
                    string notifSql = @"
                        INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                        SELECT sp.user_id, 
                               'Resident Out of Station Notice', 
                               CONCAT(u.user_name, ' is out of station (', @action, '). ', COALESCE(CONCAT('Deliver to ', alt.name, ' at ', COALESCE(alt.address, 'neighbour house')), 'Services paused.')),
                               'ALTERNATE',
                               0,
                               NOW()
                        FROM Subscription s
                        JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                        JOIN `User` u ON s.resident_id = u.user_id
                        LEFT JOIN Alternate alt ON alt.alternate_id = @alternateId
                        WHERE s.resident_id = @userId AND s.status = 'ACTIVE';
                    ";
                    await conn.ExecuteAsync(notifSql, new { userId, action, alternateId });
                }
                else if (userRole.ToUpper() == "PROVIDER")
                {
                    string notifSql = @"
                        INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                        SELECT s.resident_id,
                               'Provider Out of Station Notice',
                               CONCAT(up.user_name, ' is out of station. ', COALESCE(CONCAT('Covered by colleague ', alt.name), 'Services temporarily paused.')),
                               'ALTERNATE',
                               0,
                               NOW()
                        FROM Subscription s
                        JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                        JOIN `User` up ON sp.user_id = up.user_id
                        LEFT JOIN Alternate alt ON alt.alternate_id = @alternateId
                        WHERE sp.user_id = @userId AND s.status = 'ACTIVE';
                    ";
                    await conn.ExecuteAsync(notifSql, new { userId, alternateId });
                }
            }
            catch {}

            return oosId;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all vacation periods for a user.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: ID of the user.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of vacation periods and any assigned alternate's name and phone.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByUser(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple 2-table query joining OutOfStation with Alternate
            string sql = @"
                SELECT oos.oos_id AS OosId, 
                       oos.user_id AS UserId, 
                       oos.user_role AS UserRole,
                       oos.start_date AS StartDate, 
                       oos.end_date AS EndDate,
                       oos.action AS Action, 
                       oos.alternate_id AS AlternateId,
                       alt.name AS AlternateName, 
                       alt.phone AS AlternatePhone,
                       oos.status AS Status, 
                       oos.created_at AS CreatedAt
                FROM OutOfStation oos
                LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                WHERE oos.user_id = @userId
                ORDER BY oos.start_date DESC;
            ";

            return await conn.QueryAsync(sql, new { userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Cancels an out-of-station vacation period.
        // 📥 INPUTS / PARAMETERS:
        //    - oosId: The vacation record ID.
        //    - userId: ID of the user (security check).
        // 💾 WHAT IT SAVES: Sets status to 'CANCELLED' in OutOfStation table.
        // 📤 WHAT IT RETURNS: Number of rows updated (1).
        // ========================================================================
        public async Task<int> Cancel(int oosId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE OutOfStation SET status = 'CANCELLED' WHERE (oos_id = @oosId OR (@oosId = 0 AND status = 'ACTIVE')) AND user_id = @userId;";
            int affected = await conn.ExecuteAsync(sql, new { oosId, userId });

            // Notify counterpart users that services have resumed
            try
            {
                string resNotifSql = @"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    SELECT sp.user_id,
                           'Services Resumed',
                           CONCAT(u.user_name, ' has resumed regular services.'),
                           'VISIT',
                           0,
                           NOW()
                    FROM Subscription s
                    JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                    JOIN `User` u ON s.resident_id = u.user_id
                    WHERE s.resident_id = @userId AND s.status = 'ACTIVE';
                ";
                await conn.ExecuteAsync(resNotifSql, new { userId });
            }
            catch {}

            return affected;
        }
    }
}
