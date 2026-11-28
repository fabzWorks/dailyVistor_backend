using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public class ServiceRepository
    {
        private readonly SqlConnectionFactory _db;

        public ServiceRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> Create(string service)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO Service (service) VALUES (@service);
                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { service });
        }

        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "SELECT service_id AS ServiceId, service AS Service FROM Service ORDER BY service ASC;";
            return await conn.QueryAsync(query);
        }

        public async Task<dynamic?> GetById(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "SELECT service_id AS ServiceId, service AS Service FROM Service WHERE service_id = @id;";
            return await conn.QueryFirstOrDefaultAsync(query, new { id });
        }

        public async Task<int> Update(int id, string service)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "UPDATE Service SET service = @service WHERE service_id = @id;";
            return await conn.ExecuteAsync(query, new { id, service });
        }

        public async Task<int> Delete(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM Service WHERE service_id = @id;";
            return await conn.ExecuteAsync(query, new { id });
        }
    }
}
