using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 👥 ALTERNATE REPOSITORY
    // Manages:
    // 1. Resident Neighbours & Family (who receive milk/news when resident is away)
    // 2. Visitor Backup Colleagues (who cover routes when provider is sick)
    // ============================================================================
    public class AlternateRepository
    {
        private readonly SqlConnectionFactory _db;

        public AlternateRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Adds a new alternate (neighbour or colleague).
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The resident or provider adding the alternate.
        //    - userRole: 'RESIDENT' or 'PROVIDER'.
        //    - name: Name of the alternate (e.g. "Ahmad Raza").
        //    - phone: Contact number (e.g. "0300-1234567").
        //    - address: Delivery address.
        //    - locationNote: e.g. "Next door (right)".
        //    - alternateType: 'NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP'.
        // 💾 WHAT IT SAVES: Inserts a new row into the Alternate table.
        // 📤 WHAT IT RETURNS: The newly generated alternate_id.
        // ========================================================================
        public async Task<int> Create(int userId, string userRole, string name, string phone, string? address, string? locationNote, string alternateType)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO Alternate (user_id, user_role, name, phone, address, location_note, alternate_type, status)
                VALUES (@userId, @userRole, @name, @phone, @address, @locationNote, @alternateType, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            return await conn.ExecuteScalarAsync<int>(sql, new { userId, userRole, name, phone, address, locationNote, alternateType });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all alternates added by a user.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The ID of the resident or provider.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of neighbours or backup colleagues for this user.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByUser(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple basic SELECT query
            string sql = @"
                SELECT alternate_id AS AlternateId, 
                       user_id AS UserId, 
                       user_role AS UserRole,
                       name AS Name, 
                       phone AS Phone, 
                       address AS Address, 
                       location_note AS LocationNote,
                       alternate_type AS AlternateType, 
                       status AS Status, 
                       created_at AS CreatedAt
                FROM Alternate
                WHERE user_id = @userId
                ORDER BY alternate_id DESC;
            ";

            return await conn.QueryAsync(sql, new { userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Deletes an alternate from the user's list.
        // 📥 INPUTS / PARAMETERS:
        //    - alternateId: ID of alternate to remove.
        //    - userId: ID of the user who owns it (security check).
        // 💾 WHAT IT SAVES: Deletes the row from Alternate table.
        // 📤 WHAT IT RETURNS: Number of rows deleted (1).
        // ========================================================================
        public async Task<int> Delete(int alternateId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "DELETE FROM Alternate WHERE alternate_id = @alternateId AND user_id = @userId;";
            return await conn.ExecuteAsync(sql, new { alternateId, userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Updates status of an alternate (e.g. ACTIVE or PENDING).
        // 📥 INPUTS / PARAMETERS:
        //    - alternateId: ID of alternate to update.
        //    - status: 'ACTIVE' or 'PENDING'.
        // 💾 WHAT IT SAVES: Updates status column in Alternate table.
        // 📤 WHAT IT RETURNS: Number of rows updated (1).
        // ========================================================================
        public async Task<int> UpdateStatus(int alternateId, string status)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Alternate SET status = @status WHERE alternate_id = @alternateId;";
            return await conn.ExecuteAsync(sql, new { alternateId, status });
        }
    }
}
