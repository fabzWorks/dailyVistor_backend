using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public class AddressRepository
    {
        private readonly SqlConnectionFactory _db;

        public AddressRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = null, string? addressLine = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO Address 
                (user_id, latitude, longitude, country, province, city, area, location_type, address_line)
                VALUES 
                (@userId, @latitude, @longitude, @country, @province, @city, @area, @locationType, @addressLine);

                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { userId, latitude, longitude, country, province, city, area, locationType, addressLine });
        }

        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    address_id AS AddressId,
                    user_id AS UserId,
                    latitude AS Latitude,
                    longitude AS Longitude,
                    country AS Country,
                    province AS Province,
                    city AS City,
                    area AS Area,
                    location_type AS LocationType,
                    address_line AS AddressLine,
                    created_at AS CreatedAt
                FROM Address;
            ";
            return await conn.QueryAsync(query);
        }

        public async Task<dynamic?> GetById(int addressId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    address_id AS AddressId,
                    user_id AS UserId,
                    latitude AS Latitude,
                    longitude AS Longitude,
                    country AS Country,
                    province AS Province,
                    city AS City,
                    area AS Area,
                    location_type AS LocationType,
                    address_line AS AddressLine,
                    created_at AS CreatedAt
                FROM Address
                WHERE address_id = @addressId;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { addressId });
        }

        public async Task<IEnumerable<dynamic>> GetByUserId(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    address_id AS AddressId,
                    user_id AS UserId,
                    latitude AS Latitude,
                    longitude AS Longitude,
                    country AS Country,
                    province AS Province,
                    city AS City,
                    area AS Area,
                    location_type AS LocationType,
                    address_line AS AddressLine,
                    created_at AS CreatedAt
                FROM Address
                WHERE user_id = @userId
                ORDER BY address_id DESC;
            ";
            return await conn.QueryAsync(query, new { userId });
        }

        public async Task<int> Update(int addressId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = null, string? addressLine = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE Address
                SET latitude = @latitude,
                    longitude = @longitude,
                    country = @country,
                    province = @province,
                    city = @city,
                    area = @area,
                    location_type = @locationType,
                    address_line = @addressLine
                WHERE address_id = @addressId;
            ";
            return await conn.ExecuteAsync(query, new { addressId, latitude, longitude, country, province, city, area, locationType, addressLine });
        }

        public async Task<int> Delete(int addressId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM Address WHERE address_id = @addressId;";
            return await conn.ExecuteAsync(query, new { addressId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets nearby users with their coordinates and area.
        // 📥 INPUTS / PARAMETERS:
        //    - currentUserId: The user requesting (to exclude self).
        //    - role: 'RESIDENT' or 'PROVIDER'.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of users with user_name, contact_no, latitude, longitude, and area.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetNearbyUsers(int currentUserId, string role)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT u.user_id AS UserId,
                       u.user_name AS UserName,
                       u.contact_no AS ContactNo,
                       u.role AS Role,
                       a.latitude AS Latitude,
                       a.longitude AS Longitude,
                       a.area AS Area,
                       a.address_line AS AddressLine
                FROM `User` u
                JOIN Address a ON u.user_id = a.user_id
                WHERE u.user_id != @currentUserId AND u.role = @role;
            ";
            return await conn.QueryAsync(query, new { currentUserId, role });
        }

        public async Task<int> UpsertUserAddress(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string findSql = "SELECT address_id FROM Address WHERE user_id = @userId ORDER BY address_id DESC LIMIT 1;";
            var existingId = await conn.QueryFirstOrDefaultAsync<int?>(findSql, new { userId });
            if (existingId.HasValue && existingId.Value > 0)
            {
                return await Update(existingId.Value, latitude, longitude, country, province, city, area, locationType, addressLine);
            }
            else
            {
                return await Create(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
            }
        }
    }
}
