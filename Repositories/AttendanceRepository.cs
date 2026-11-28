using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 📅 ATTENDANCE REPOSITORY
    // Manages:
    // 1. Calendar records (Green check = PRESENT, Red X = ABSENT, Blue = OUT_OF_STATION)
    // 2. Real-time visit workflow (Upcoming -> Arrived -> Approved -> Completed)
    // 3. Resident day skip or quantity adjustment
    // ============================================================================
    public class AttendanceRepository
    {
        private readonly SqlConnectionFactory _db;

        public AttendanceRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets monthly calendar attendance records for a subscription.
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: The subscription to check.
        //    - year (optional): e.g. 2026.
        //    - month (optional): e.g. 2 (for February).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of daily attendance records for the calendar view.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                SELECT attendance_id AS AttendanceId, 
                       subscription_id AS SubscriptionId,
                       attendance_date AS AttendanceDate, 
                       status AS Status,
                       visit_status AS VisitStatus, 
                       is_skipped AS IsSkipped,
                       quantity AS Quantity, 
                       notes AS Notes, 
                       updated_at AS UpdatedAt
                FROM Attendance
                WHERE subscription_id = @subscriptionId
                  AND (@year IS NULL OR YEAR(attendance_date) = @year)
                  AND (@month IS NULL OR MONTH(attendance_date) = @month)
                ORDER BY attendance_date ASC;
            ";

            return await conn.QueryAsync(sql, new { subscriptionId, year, month });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets today's delivery jobs for a provider's route.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: The service provider's ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of households to deliver to today with current visit status.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetTodayJobsForProvider(int providerId, DateTime? date = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            DateTime today = date?.Date ?? DateTime.Today;

            string sql = @"
                SELECT s.subscription_id AS SubscriptionId,
                       s.resident_id AS ResidentId,
                       u.user_name AS ResidentName,
                       u.contact_no AS ResidentContact,
                       srv.service AS ServiceName,
                       s.product_details AS ProductDetails,
                       s.visit_time AS VisitTime,
                       s.visit_end_time AS VisitEndTime,
                       s.schedule AS Schedule,
                       s.start_date AS StartDate,
                       s.groups_json AS GroupsJson,
                       COALESCE(att.visit_status, 'UPCOMING') AS VisitStatus,
                       COALESCE(att.status, 'PENDING') AS AttendanceStatus,
                       COALESCE(att.is_skipped, 0) AS IsSkipped,
                       COALESCE(att.quantity, 1.0) AS Quantity,
                       att.notes AS Notes,
                       att.resident_note AS ResidentNote,
                       (SELECT CONCAT_WS(', ', ad.address_line, ad.area, ad.city) FROM Address ad WHERE ad.user_id = s.resident_id ORDER BY ad.address_id DESC LIMIT 1) AS ResidentAddress,
                       (SELECT ad.latitude FROM Address ad WHERE ad.user_id = s.resident_id ORDER BY ad.address_id DESC LIMIT 1) AS ResidentLatitude,
                       (SELECT ad.longitude FROM Address ad WHERE ad.user_id = s.resident_id ORDER BY ad.address_id DESC LIMIT 1) AS ResidentLongitude,
                       @today AS AttendanceDate
                FROM Subscription s
                JOIN `User` u ON s.resident_id = u.user_id
                JOIN Service srv ON s.service_id = srv.service_id
                LEFT JOIN Attendance att ON s.subscription_id = att.subscription_id AND att.attendance_date = @today
                WHERE s.provider_id = @providerId AND s.status = 'ACTIVE'
                ORDER BY s.visit_time ASC;
            ";

            var rows = await conn.QueryAsync(sql, new { providerId, today });
            return ForThatDay(rows, today);
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets daily service schedule or history for a resident.
        // 📥 INPUTS / PARAMETERS:
        //    - residentId: The resident's User ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of services taken or to be taken on this date with status and quantity.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetJobsForResident(int residentId, DateTime? date = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            DateTime targetDate = date?.Date ?? DateTime.Today;

            string sql = @"
                SELECT s.subscription_id AS SubscriptionId,
                       s.provider_id AS ProviderId,
                       s.service_id AS ServiceId,
                       srv.service AS ServiceName,
                       pu.user_name AS ProviderName,
                       pu.user_email AS ProviderEmail,
                       pu.contact_no AS ProviderContact,
                       s.product_details AS ProductDetails,
                       s.visit_time AS VisitTime,
                       s.visit_end_time AS VisitEndTime,
                       s.schedule AS Schedule,
                       s.start_date AS StartDate,
                       s.groups_json AS GroupsJson,
                       s.daily_rate AS DailyRate,
                       COALESCE(att.visit_status, 'UPCOMING') AS VisitStatus,
                       COALESCE(att.status, 'PENDING') AS AttendanceStatus,
                       COALESCE(att.is_skipped, 0) AS IsSkipped,
                       COALESCE(att.quantity, 1.0) AS Quantity,
                       att.notes AS Notes,
                       att.resident_note AS ResidentNote,
                       @targetDate AS AttendanceDate
                FROM Subscription s
                JOIN Service srv ON s.service_id = srv.service_id
                JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                JOIN `User` pu ON sp.user_id = pu.user_id
                LEFT JOIN Attendance att ON s.subscription_id = att.subscription_id AND att.attendance_date = @targetDate
                WHERE s.resident_id = @residentId AND s.status = 'ACTIVE'
                ORDER BY s.visit_time ASC;
            ";

            var rows = await conn.QueryAsync(sql, new { residentId, targetDate });
            return ForThatDay(rows, targetDate);
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Updates visit progress ("I am Arrived" ➔ "Completed").
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: Which subscription.
        //    - visitDate: Date of the delivery.
        //    - visitStatus: 'ARRIVED', 'APPROVED', 'COMPLETED'.
        //    - status (optional): 'PRESENT', 'ABSENT', 'OUT_OF_STATION'.
        //    - notes (optional): Delivery notes.
        // 💾 WHAT IT SAVES: Writes/updates the row in the Attendance table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // ========================================================================
        public async Task<int> MarkVisit(int subscriptionId, DateTime visitDate, string visitStatus, string? status = null, string? notes = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string finalStatus = status ?? (visitStatus == "COMPLETED" || visitStatus == "APPROVED" ? "PRESENT" : "PENDING");

            string sql = @"
                INSERT INTO Attendance 
                    (subscription_id, attendance_date, status, visit_status, notes)
                VALUES 
                    (@subscriptionId, @visitDate, @finalStatus, @visitStatus, @notes)
                ON DUPLICATE KEY UPDATE 
                    visit_status = @visitStatus,
                    status = IF(@finalStatus IS NOT NULL, @finalStatus, status),
                    notes = COALESCE(@notes, notes);
            ";

            return await conn.ExecuteAsync(sql, new
            {
                subscriptionId,
                visitDate = visitDate.Date,
                finalStatus,
                visitStatus,
                notes
            });
        }


        // ========================================================================
        // DELIVERY FLOW (visitor taps Navigate -> 10 min alert -> Arrived -> resident OK)
        // ========================================================================

        // Visitor tapped "Navigate": the trip starts, the resident sees "On the way".
        public async Task<int> StartTrip(int subscriptionId, DateTime date)
        {
            using IDbConnection conn = _db.CreateConnection();
            return await conn.ExecuteAsync(@"
                INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status)
                VALUES (@subscriptionId, @date, 'PENDING', 'ON_THE_WAY')
                ON DUPLICATE KEY UPDATE
                    visit_status = IF(visit_status = 'UPCOMING', 'ON_THE_WAY', visit_status);",
                new { subscriptionId, date = date.Date });
        }

        // The visitor is <= 10 minutes away. Creates ONE notification for the resident per delivery per day.
        // Returns true when a notification was sent now, false when it had been sent before.
        public async Task<bool> MarkNear(int subscriptionId, DateTime date, int etaMinutes)
        {
            using IDbConnection conn = _db.CreateConnection();
            var already = await conn.ExecuteScalarAsync<DateTime?>(
                "SELECT near_notified_at FROM Attendance WHERE subscription_id = @subscriptionId AND attendance_date = @date",
                new { subscriptionId, date = date.Date });
            if (already != null) return false;

            await conn.ExecuteAsync(@"
                INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status, near_notified_at)
                VALUES (@subscriptionId, @date, 'PENDING', 'ON_THE_WAY', NOW())
                ON DUPLICATE KEY UPDATE
                    visit_status = IF(visit_status = 'UPCOMING', 'ON_THE_WAY', visit_status),
                    near_notified_at = COALESCE(near_notified_at, NOW());",
                new { subscriptionId, date = date.Date });

            string message = $"about {Math.Max(1, etaMinutes)} min away";
            await conn.ExecuteAsync(@"
                INSERT INTO Notification (user_id, title, message, type, is_read)
                SELECT s.resident_id,
                       'Visitor is almost here',
                       CONCAT(pu.user_name, ' (', srv.service, ') is ', @message, '. You can leave an instruction for the visitor now.'),
                       'ARRIVAL', 0
                FROM Subscription s
                JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                JOIN `User` pu ON sp.user_id = pu.user_id
                JOIN Service srv ON s.service_id = srv.service_id
                WHERE s.subscription_id = @subscriptionId;",
                new { subscriptionId, message });
            return true;
        }

        // Resident writes an instruction (read-only for the visitor).
        public async Task<int> SaveResidentNote(int subscriptionId, DateTime date, string? note)
        {
            using IDbConnection conn = _db.CreateConnection();
            string? clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (clean != null && clean.Length > 500) clean = clean.Substring(0, 500);

            int rows = await conn.ExecuteAsync(@"
                INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status, resident_note)
                VALUES (@subscriptionId, @date, 'PENDING', 'UPCOMING', @clean)
                ON DUPLICATE KEY UPDATE resident_note = @clean;",
                new { subscriptionId, date = date.Date, clean });

            if (clean != null)
            {
                try
                {
                    await conn.ExecuteAsync(@"
                        INSERT INTO Notification (user_id, title, message, type, is_read)
                        SELECT sp.user_id, 'New instruction from resident',
                               CONCAT(ru.user_name, ': ', @clean), 'VISIT', 0
                        FROM Subscription s
                        JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                        JOIN `User` ru ON s.resident_id = ru.user_id
                        WHERE s.subscription_id = @subscriptionId;",
                        new { subscriptionId, clean });
                }
                catch { }
            }
            return rows;
        }

        // Called after every visit-status change: "I am arrived" tells the resident, "OK/completed" tells the visitor.
        public async Task NotifyVisitChange(int subscriptionId, string visitStatus)
        {
            using IDbConnection conn = _db.CreateConnection();
            string status = (visitStatus ?? "").ToUpper();

            if (status == "ARRIVED")
            {
                await conn.ExecuteAsync("UPDATE Attendance SET arrived_at = COALESCE(arrived_at, NOW()) WHERE subscription_id = @subscriptionId AND attendance_date = CURDATE();", new { subscriptionId });
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read)
                    SELECT s.resident_id, 'Visitor has arrived',
                           CONCAT(pu.user_name, ' has arrived with your ', srv.service, '. Tap OK to confirm the delivery.'),
                           'ARRIVED', 0
                    FROM Subscription s
                    JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                    JOIN `User` pu ON sp.user_id = pu.user_id
                    JOIN Service srv ON s.service_id = srv.service_id
                    WHERE s.subscription_id = @subscriptionId;", new { subscriptionId });
            }
            else if (status == "COMPLETED" || status == "APPROVED" || status == "DECLINED")
            {
                string title = status == "DECLINED" ? "Delivery declined" : "Delivery completed";
                string text = status == "DECLINED" ? "The resident declined this delivery." : "The resident confirmed this delivery. It is now marked as completed.";
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read)
                    SELECT sp.user_id, @title, CONCAT(ru.user_name, ' - ', srv.service, ': ', @text), 'COMPLETION', 0
                    FROM Subscription s
                    JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                    JOIN `User` ru ON s.resident_id = ru.user_id
                    JOIN Service srv ON s.service_id = srv.service_id
                    WHERE s.subscription_id = @subscriptionId;", new { subscriptionId, title, text });
            }
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Resident modifies a single day (change quantity or skip day).
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: Which subscription.
        //    - date: The date being edited.
        //    - isSkipped: true if resident wants to skip delivery that day.
        //    - quantity: optional new quantity (e.g. 3L instead of 2L).
        //    - notes: optional note.
        // 💾 WHAT IT SAVES: Updates that specific day in Attendance table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // ========================================================================
        public async Task<int> AdjustDay(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            using IDbConnection conn = _db.CreateConnection();
            string status = isSkipped ? "ABSENT" : "PENDING";

            string sql = @"
                INSERT INTO Attendance 
                    (subscription_id, attendance_date, status, is_skipped, quantity, notes)
                VALUES 
                    (@subscriptionId, @date, @status, @isSkipped, @quantity, @notes)
                ON DUPLICATE KEY UPDATE 
                    is_skipped = @isSkipped,
                    quantity = @quantity,
                    status = IF(@isSkipped = 1, 'ABSENT', status),
                    notes = COALESCE(@notes, notes);
            ";

            return await conn.ExecuteAsync(sql, new
            {
                subscriptionId,
                date = date.Date,
                status,
                isSkipped = isSkipped ? 1 : 0,
                quantity,
                notes
            });
        }

        public async Task<int> RequestAdjustment(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            using IDbConnection conn = _db.CreateConnection();
            string status = isSkipped ? "ABSENT" : "PENDING";
            string visitStatus = "REQUESTED";

            string sql = @"
                INSERT INTO Attendance 
                    (subscription_id, attendance_date, status, visit_status, is_skipped, quantity, notes, marked_by)
                VALUES 
                    (@subscriptionId, @date, @status, @visitStatus, @isSkipped, @quantity, @notes, 'RESIDENT')
                ON DUPLICATE KEY UPDATE 
                    is_skipped = @isSkipped,
                    quantity = @quantity,
                    notes = @notes,
                    visit_status = @visitStatus,
                    status = IF(@isSkipped = 1, 'ABSENT', status),
                    marked_by = 'RESIDENT';
            ";

            int rows = await conn.ExecuteAsync(sql, new
            {
                subscriptionId,
                date = date.Date,
                status,
                visitStatus,
                isSkipped = isSkipped ? 1 : 0,
                quantity,
                notes
            });

            // Insert Notification for the Provider
            string notifySql = @"
                INSERT INTO Notification (user_id, title, message, type)
                SELECT sp.user_id, 
                       'Service Adjustment Request', 
                       CONCAT(ru.user_name, ' requested ', 
                              IF(@isSkipped = 1, 'to pause delivery', CONCAT(COALESCE(@quantity, 1.0), 'L ', COALESCE(@notes, ''))), 
                              ' on ', DATE_FORMAT(@date, '%b %d')), 
                       'REQUEST'
                FROM Subscription s
                JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                JOIN `User` ru ON s.resident_id = ru.user_id
                WHERE s.subscription_id = @subscriptionId;
            ";
            try { await conn.ExecuteAsync(notifySql, new { subscriptionId, date = date.Date, isSkipped = isSkipped ? 1 : 0, quantity, notes }); } catch { }

            return rows;
        }

        public async Task<int> RespondAdjustment(int subscriptionId, DateTime date, string action, decimal? counterQuantity = null, string? counterNotes = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string visitStatus = "APPROVED";
            string notifyMsg = "Your provider accepted your service adjustment request.";

            if (action.ToUpper() == "COUNTER")
            {
                visitStatus = "COUNTER_OFFER";
                notifyMsg = $"Provider proposed counter-offer: {counterQuantity ?? 1.0m}L ({counterNotes ?? "Limited stock"}).";
            }
            else if (action.ToUpper() == "DECLINE")
            {
                visitStatus = "DECLINED";
                notifyMsg = $"Provider declined the modification request. ({counterNotes ?? "Unavailable"}).";
            }

            string sql = @"
                UPDATE Attendance
                SET visit_status = @visitStatus,
                    quantity = IF(@action = 'COUNTER' AND @counterQuantity IS NOT NULL, @counterQuantity, quantity),
                    notes = IF(@action = 'COUNTER' AND @counterNotes IS NOT NULL, @counterNotes, notes),
                    marked_by = 'PROVIDER'
                WHERE subscription_id = @subscriptionId AND attendance_date = @date;
            ";

            int rows = await conn.ExecuteAsync(sql, new
            {
                subscriptionId,
                date = date.Date,
                visitStatus,
                action = action.ToUpper(),
                counterQuantity,
                counterNotes
            });

            // Notify Resident
            string notifySql = @"
                INSERT INTO Notification (user_id, title, message, type)
                SELECT s.resident_id, 
                       'Service Request Update', 
                       @notifyMsg, 
                       'REQUEST'
                FROM Subscription s
                WHERE s.subscription_id = @subscriptionId;
            ";
            try { await conn.ExecuteAsync(notifySql, new { subscriptionId, notifyMsg }); } catch { }

            return rows;
        }

        // A subscription is only on the list on the days it really runs (e.g. Monday + Wednesday), from its start date on.
        // For that weekday the time window and the products of the matching day group are shown.
        private static IEnumerable<dynamic> ForThatDay(IEnumerable<dynamic> rows, DateTime date)
        {
            string dayName = date.DayOfWeek.ToString();
            string shortDay = dayName.Substring(0, 3);
            var result = new List<dynamic>();
            foreach (var r in rows)
            {
                if (!ScheduleLogic.DayMatches((string?)r.Schedule, dayName)) continue;
                if (r.StartDate != null && Convert.ToDateTime(r.StartDate).Date > date.Date) continue;

                var groups = ScheduleLogic.GroupsFromJson((string?)r.GroupsJson);
                var group = groups.FirstOrDefault(g => g.Days.Contains(shortDay));
                if (group != null)
                {
                    var row = (IDictionary<string, object>)r;
                    row["VisitTime"] = TimeSpan.Parse(group.From);
                    row["VisitEndTime"] = TimeSpan.Parse(group.To);
                    if (group.Items.Count > 0)
                        row["ProductDetails"] = string.Join(", ", group.Items.Select(i => $"{i.ProductName} x{i.Quantity:0.##}"));
                }
                result.Add(r);
            }
            return result.OrderBy(x => (TimeSpan)x.VisitTime).ToList();
        }
    }
}
