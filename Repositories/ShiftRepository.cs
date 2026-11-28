using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public class ShiftRepository
    {
        private readonly SqlConnectionFactory _db;

        public ShiftRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> Create(int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO Shift 
                (provider_id, start_time, end_time, days, label)
                VALUES 
                (@providerId, @startTime, @endTime, @days, @label);

                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { providerId, startTime, endTime, days, label });
        }

        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    shift_id AS ShiftId,
                    provider_id AS ProviderId,
                    start_time AS StartTime,
                    end_time AS EndTime,
                    days AS Days,
                    label AS Label
                FROM Shift;
            ";
            return await conn.QueryAsync(query);
        }

        public async Task<dynamic?> GetById(int shiftId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    shift_id AS ShiftId,
                    provider_id AS ProviderId,
                    start_time AS StartTime,
                    end_time AS EndTime,
                    days AS Days,
                    label AS Label
                FROM Shift
                WHERE shift_id = @shiftId;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { shiftId });
        }

        public async Task<IEnumerable<dynamic>> GetByProviderId(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    shift_id AS ShiftId,
                    provider_id AS ProviderId,
                    start_time AS StartTime,
                    end_time AS EndTime,
                    days AS Days,
                    label AS Label
                FROM Shift
                WHERE provider_id = @providerId;
            ";
            return await conn.QueryAsync(query, new { providerId });
        }

        public async Task<int> Update(int shiftId, int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE Shift
                SET provider_id = @providerId,
                    start_time = @startTime,
                    end_time = @endTime,
                    days = @days,
                    label = @label
                WHERE shift_id = @shiftId;
            ";
            return await conn.ExecuteAsync(query, new { shiftId, providerId, startTime, endTime, days, label });
        }

        public async Task<int> Delete(int shiftId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM Shift WHERE shift_id = @shiftId;";
            return await conn.ExecuteAsync(query, new { shiftId });
        }
    }
}
