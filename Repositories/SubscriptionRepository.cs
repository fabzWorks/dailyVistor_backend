using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 📋 SUBSCRIPTION REPOSITORY
    // Manages active delivery agreements between residents and service providers
    // ============================================================================
    public class SubscriptionRepository
    {
        private readonly SqlConnectionFactory _db;

        public SubscriptionRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets a single subscription by its ID.
        // 📥 INPUTS / PARAMETERS:
        //    - id: The subscription_id (e.g., 1).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: Subscription details including resident name, schedule, visit time, and daily rate.
        // ========================================================================
        public async Task<dynamic?> GetById(int id)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple basic SQL query joining User and Service
            string sql = @"
                SELECT s.subscription_id AS SubscriptionId,
                       s.request_id AS RequestId,
                       s.resident_id AS ResidentId,
                       u.user_name AS ResidentName,
                       u.contact_no AS ResidentContact,
                       s.provider_id AS ProviderId,
                       s.service_id AS ServiceId,
                       srv.service AS ServiceName,
                       s.product_details AS ProductDetails,
                       s.schedule AS Schedule,
                       s.visit_time AS VisitTime,
                       s.visit_end_time AS VisitEndTime,
                       s.daily_rate AS DailyRate,
                       s.groups_json AS GroupsJson,
                       s.start_date AS StartDate,
                       s.status AS Status,
                       s.created_at AS CreatedAt
                FROM Subscription s
                JOIN `User` u ON s.resident_id = u.user_id
                JOIN Service srv ON s.service_id = srv.service_id
                WHERE s.subscription_id = @id;
            ";

            return await conn.QueryFirstOrDefaultAsync(sql, new { id });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all active subscriptions for a resident.
        // 📥 INPUTS / PARAMETERS:
        //    - residentId: The User ID of the resident (e.g., 1).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of services the resident is currently subscribed to.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByResident(int residentId)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                SELECT s.subscription_id AS SubscriptionId,
                       s.request_id AS RequestId,
                       s.resident_id AS ResidentId,
                       s.provider_id AS ProviderId,
                       sp.user_id AS ProviderUserId,
                       up.user_name AS ProviderName,
                       up.contact_no AS ProviderContact,
                       CONCAT_WS(', ', pa.address_line, pa.area, pa.city) AS ProviderAddress,
                       s.groups_json AS GroupsJson,
                       s.start_date AS StartDate,
                       s.service_id AS ServiceId,
                       srv.service AS ServiceName,
                       s.product_details AS ProductDetails,
                       s.schedule AS Schedule,
                       s.visit_time AS VisitTime,
                       s.visit_end_time AS VisitEndTime,
                       s.daily_rate AS DailyRate,
                       s.status AS Status,
                       s.created_at AS CreatedAt,
                       CASE WHEN oos.oos_id IS NOT NULL THEN 1 ELSE 0 END AS ProviderIsOutOfStation,
                       oos.action AS ProviderOosAction,
                       alt.name AS ProviderAlternateName,
                       alt.phone AS ProviderAlternatePhone,
                       COALESCE(att.visit_status, 'UPCOMING') AS VisitStatus,
                       COALESCE(att.status, 'PENDING') AS AttendanceStatus
                FROM Subscription s
                JOIN Service srv ON s.service_id = srv.service_id
                LEFT JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                LEFT JOIN `User` up ON sp.user_id = up.user_id
                LEFT JOIN Address pa ON pa.address_id = (SELECT MAX(address_id) FROM Address WHERE user_id = up.user_id)
                LEFT JOIN OutOfStation oos ON oos.user_id = sp.user_id AND oos.status = 'ACTIVE'
                LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                LEFT JOIN Attendance att ON att.subscription_id = s.subscription_id AND att.attendance_date = CURRENT_DATE()
                WHERE s.resident_id = @residentId
                ORDER BY s.subscription_id DESC;
            ";

            return await conn.QueryAsync(sql, new { residentId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all assigned client subscriptions for a provider.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: The ServiceProvider ID (e.g., 1).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of households the provider is assigned to serve.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByProvider(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                SELECT s.subscription_id AS SubscriptionId,
                       s.request_id AS RequestId,
                       s.resident_id AS ResidentId,
                       u.user_name AS ResidentName,
                       u.contact_no AS ResidentContact,
                       COALESCE(NULLIF(CONCAT_WS(', ', a.address_line, a.area, a.city), ''), 'Address not added') AS ResidentAddress,
                       a.latitude AS ResidentLatitude,
                       a.longitude AS ResidentLongitude,
                       s.provider_id AS ProviderId,
                       sp.user_id AS ProviderUserId,
                       s.service_id AS ServiceId,
                       srv.service AS ServiceName,
                       s.product_details AS ProductDetails,
                       s.schedule AS Schedule,
                       s.visit_time AS VisitTime,
                       s.visit_end_time AS VisitEndTime,
                       s.daily_rate AS DailyRate,
                       s.status AS Status,
                       s.created_at AS CreatedAt,
                       CASE WHEN oos.oos_id IS NOT NULL THEN 1 ELSE 0 END AS IsOutOfStation,
                       oos.action AS OosAction,
                       oos.start_date AS OosStartDate,
                       oos.end_date AS OosEndDate,
                       alt.name AS AlternateName,
                       alt.phone AS AlternatePhone,
                       alt.address AS AlternateAddress,
                       s.groups_json AS GroupsJson,
                       s.start_date AS StartDate,
                       COALESCE(att.visit_status, 'UPCOMING') AS VisitStatus,
                       COALESCE(att.status, 'PENDING') AS AttendanceStatus
                FROM Subscription s
                JOIN `User` u ON s.resident_id = u.user_id
                JOIN Service srv ON s.service_id = srv.service_id
                LEFT JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                LEFT JOIN Address a ON a.address_id = (
                    SELECT MAX(address_id) FROM Address WHERE user_id = u.user_id
                )
                LEFT JOIN OutOfStation oos ON oos.user_id = u.user_id AND oos.status = 'ACTIVE'
                LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                LEFT JOIN Attendance att ON att.subscription_id = s.subscription_id AND att.attendance_date = CURRENT_DATE()
                WHERE s.provider_id = @providerId
                ORDER BY s.subscription_id DESC;
            ";

            return await conn.QueryAsync(sql, new { providerId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Creates a new active subscription.
        // 📥 INPUTS / PARAMETERS:
        //    - requestId: Optional link to original ServiceRequest.
        //    - residentId, providerId, serviceId: Keys linking the users.
        //    - productDetails: e.g. "Cow Milk 2L".
        //    - schedule: e.g. "Daily".
        //    - visitTime, visitEndTime: e.g. "07:00 AM", "08:00 AM".
        //    - dailyRate: Rate per present day (e.g. 200.00).
        // 💾 WHAT IT SAVES: Inserts a new row into the Subscription table.
        // 📤 WHAT IT RETURNS: The newly generated subscription_id.
        // ========================================================================
        public async Task<int> Create(int? requestId, int residentId, int providerId, int serviceId, string productDetails, string schedule, string visitTime, string visitEndTime, decimal dailyRate)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO Subscription 
                    (request_id, resident_id, provider_id, service_id, start_date, product_details, schedule, visit_time, visit_end_time, daily_rate, status)
                VALUES 
                    (@requestId, @residentId, @providerId, @serviceId, CURDATE(), @productDetails, @schedule, @visitTime, @visitEndTime, @dailyRate, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            int subId = await conn.ExecuteScalarAsync<int>(sql, new { requestId, residentId, providerId, serviceId, productDetails, schedule, visitTime, visitEndTime, dailyRate });

            // If this came from a request, update the request status to ACCEPTED
            if (requestId.HasValue)
            {
                await conn.ExecuteAsync("UPDATE ServiceRequest SET status = 'ACCEPTED' WHERE request_id = @requestId;", new { requestId });
            }

            return subId;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Changes status of a subscription (e.g., ACTIVE, PAUSED).
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: ID of subscription to update.
        //    - status: New status ('ACTIVE', 'PAUSED', 'COMPLETED').
        // 💾 WHAT IT SAVES: Updates the status column in the Subscription table.
        // 📤 WHAT IT RETURNS: Number of rows updated (1).
        // ========================================================================
        public async Task<int> UpdateStatus(int subscriptionId, string status)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Subscription SET status = @status WHERE subscription_id = @subscriptionId;";
            return await conn.ExecuteAsync(sql, new { subscriptionId, status });
        }
    }
}
