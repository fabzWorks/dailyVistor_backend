using Microsoft.AspNetCore.Mvc;
using Dapper;
using fyp2.Data;
using System.Data;
using System.Text.Json;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceRequestController : ControllerBase
    {
        private readonly SqlConnectionFactory _db;
        private readonly ServiceProviderRepository _providers;

        public ServiceRequestController(SqlConnectionFactory db, ServiceProviderRepository providers)
        {
            _db = db;
            _providers = providers;
        }

        // ========================================================================
        // 📌 Resident sends a request to ONE provider.
        //    Body: { residentId, providerId, serviceType, startDate, notes,
        //            groups: [ { days:["Mon","Wed"], from:"06:00", to:"07:00",
        //                        items:[ { productName:"Cow Milk", quantity:1 } ] } ] }
        //    The request is checked again here (days, time, products, capacity) so that a provider
        //    can never receive a request he can not serve.
        // ========================================================================
        [HttpPost]
        [HttpPost("/api/residents/service-request")]
        public async Task<IActionResult> CreateServiceRequest([FromBody] JsonElement body)
        {
            int residentId = ReadInt(body, "residentId");
            int providerId = ReadInt(body, "providerId");
            string notes = ReadString(body, "notes");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {
                using IDbConnection conn = _db.CreateConnection();

                // 1. The provider decides the service (not the text sent by the app)
                var provider = await conn.QueryFirstOrDefaultAsync(@"
                    SELECT sp.provider_id, sp.user_id, sp.service_id, s.service AS service_name, u.user_name
                    FROM ServiceProvider sp
                    JOIN Service s ON s.service_id = sp.service_id
                    JOIN `User` u ON u.user_id = sp.user_id
                    WHERE sp.provider_id = @providerId;", new { providerId });
                if (provider == null) return NotFound(new { message = "Service provider not found." });

                int serviceId = (int)provider.service_id;
                string serviceName = (string)provider.service_name;

                // 2. The groups (days + time + products)
                List<RequestGroup> groups = new();
                foreach (var p in body.EnumerateObject())
                    if (string.Equals(p.Name, "groups", StringComparison.OrdinalIgnoreCase))
                        groups = ScheduleLogic.GroupsFromElement(p.Value);

                if (groups.Count == 0)
                {
                    // old style request (selectedDays + fromTime + toTime)
                    var days = new List<string>();
                    foreach (var p in body.EnumerateObject())
                    {
                        if (!string.Equals(p.Name, "selectedDays", StringComparison.OrdinalIgnoreCase)) continue;
                        if (p.Value.ValueKind == JsonValueKind.Array) foreach (var d in p.Value.EnumerateArray()) days.Add(d.GetString() ?? "");
                        else days.AddRange(ScheduleLogic.ExpandDays(p.Value.GetString()));
                    }
                    groups.Add(new RequestGroup
                    {
                        Days = days.Count > 0 ? days : ScheduleLogic.Week.ToList(),
                        From = ReadString(body, "fromTime", "06:00:00"),
                        To = ReadString(body, "toTime", "07:00:00"),
                    });
                    groups = ScheduleLogic.NormalizeGroups(groups);
                }
                if (groups.Count == 0) return BadRequest(new { message = "Select at least one day." });

                // 3. Can THIS provider really serve it?
                string? problem = await ValidateAgainstProvider(conn, providerId, serviceName, groups);
                if (problem != null) return BadRequest(new { message = problem });

                // 4. Do not create the same pending request twice (double tap on "Confirm")
                int duplicate = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM ServiceRequest WHERE resident_id=@residentId AND provider_id=@providerId AND status='PENDING';",
                    new { residentId, providerId });
                if (duplicate > 0)
                {
                    return Conflict(new { message = "You already have a pending request with this provider. Wait for his answer." });
                }

                // 5. Start date
                string formattedDate = DateTime.Today.ToString("yyyy-MM-dd");
                string rawDate = ReadString(body, "startDate");
                if (!string.IsNullOrWhiteSpace(rawDate))
                {
                    if (DateTime.TryParse(rawDate, out DateTime parsedDate)) formattedDate = parsedDate.ToString("yyyy-MM-dd");
                    else if (rawDate.Length >= 10) formattedDate = rawDate.Substring(0, 10);
                }

                var allDays = ScheduleLogic.AllDays(groups);
                string daysString = string.Join(",", allDays.Select(ScheduleLogic.FullDayName));
                var (outerFrom, outerTo) = ScheduleLogic.OuterWindow(groups);

                int requestId = await conn.ExecuteScalarAsync<int>(@"
                    INSERT INTO ServiceRequest
                    (resident_id, provider_id, service_id, start_date, selected_days, from_time, to_time, status, notes, groups_json)
                    VALUES
                    (@ResidentId, @ProviderId, @ServiceId, @StartDate, @SelectedDays, @FromTime, @ToTime, 'PENDING', @Notes, @GroupsJson);
                    SELECT LAST_INSERT_ID();", new
                {
                    ResidentId = residentId,
                    ProviderId = providerId,
                    ServiceId = serviceId,
                    StartDate = formattedDate,
                    SelectedDays = daysString,
                    FromTime = ScheduleLogic.ToHms(outerFrom),
                    ToTime = ScheduleLogic.ToHms(outerTo),
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 480 ? notes.Substring(0, 480) : notes),
                    GroupsJson = ScheduleLogic.GroupsToJson(groups)
                });

                // 6. Notify the provider
                try
                {
                    string resName = await conn.ExecuteScalarAsync<string>("SELECT user_name FROM `User` WHERE user_id = @residentId LIMIT 1;", new { residentId }) ?? "Resident";
                    string summary = string.Join(" | ", groups.Select(g =>
                        $"{string.Join(",", g.Days)} {g.From.Substring(0, 5)}-{g.To.Substring(0, 5)}" +
                        (g.Items.Count > 0 ? $" ({string.Join(", ", g.Items.Select(i => $"{i.ProductName} x{i.Quantity:0.##}"))})" : "")));
                    if (summary.Length > 300) summary = summary.Substring(0, 297) + "...";
                    await conn.ExecuteAsync(@"
                        INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                        VALUES (@UserId, 'New Service Request', @Message, 'REQUEST', 0, NOW());",
                        new { UserId = (int)provider.user_id, Message = $"{resName} requested {serviceName}: {summary}" });
                }
                catch (Exception ex) { Console.WriteLine("[Notification] provider notification failed: " + ex.Message); }

                var prices = await _providers.GetPriceMap(providerId);
                var (monthly, _, _) = ScheduleLogic.Estimate(groups, prices);

                return StatusCode(201, new
                {
                    message = "Service request sent successfully",
                    requestId,
                    status = "PENDING",
                    estimatedMonthly = monthly
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Service request failed: " + ex.Message });
            }
        }

        /// <summary>null = the provider can serve this request; otherwise the reason (shown to the resident).</summary>
        private async Task<string?> ValidateAgainstProvider(IDbConnection conn, int providerId, string serviceName, List<RequestGroup> groups)
        {
            var shifts = await _providers.GetShiftWindows(providerId);
            var prices = await _providers.GetPriceMap(providerId);
            bool garbage = ScheduleLogic.IsGarbageService(serviceName);

            foreach (var g in groups)
            {
                ScheduleLogic.TryParseTime(g.From, out var f);
                ScheduleLogic.TryParseTime(g.To, out var t);
                foreach (var day in g.Days)
                    if (!ScheduleLogic.ShiftsCover(shifts, day, f, t))
                        return $"This provider does not work on {ScheduleLogic.FullDayName(day)} between {g.From.Substring(0, 5)} and {g.To.Substring(0, 5)}.";

                if (!garbage)
                    foreach (var item in g.Items)
                        if (!prices.ContainsKey(ScheduleLogic.NormalizeProduct(item.ProductName)))
                            return $"This provider does not sell {item.ProductName}.";
            }

            var existing = (await conn.QueryAsync(@"
                SELECT schedule, visit_time, visit_end_time, groups_json
                FROM Subscription WHERE provider_id = @providerId AND status = 'ACTIVE';", new { providerId }))
                .Select(r => (List<RequestGroup>)ScheduleLogic.GroupsOfSubscription((string?)r.schedule, (string?)(r.visit_time?.ToString()), (string?)(r.visit_end_time?.ToString()), (string?)r.groups_json))
                .ToList();
            var (ok, _) = ScheduleLogic.CheckCapacity(groups, existing, shifts);
            if (!ok) return "This provider is fully booked for the selected time (maximum 6 residents per hour).";
            return null;
        }

        private static int ReadInt(JsonElement body, string name)
        {
            foreach (var p in body.EnumerateObject())
            {
                if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                if (p.Value.ValueKind == JsonValueKind.Number) return p.Value.GetInt32();
                if (int.TryParse(p.Value.GetString(), out var v)) return v;
            }
            return 0;
        }

        private static string ReadString(JsonElement body, string name, string fallback = "")
        {
            foreach (var p in body.EnumerateObject())
            {
                if (!string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                if (p.Value.ValueKind == JsonValueKind.String) return p.Value.GetString() ?? fallback;
                if (p.Value.ValueKind != JsonValueKind.Null && p.Value.ValueKind != JsonValueKind.Undefined) return p.Value.ToString() ?? fallback;
            }
            return fallback;
        }

        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                SELECT sr.request_id AS RequestId,
                       sr.resident_id AS ResidentId,
                       u.user_name AS ResidentName,
                       u.contact_no AS ResidentContact,
                       CONCAT_WS(', ', a.address_line, a.area, a.city) AS ResidentAddress,
                       sr.provider_id AS ProviderId,
                       sr.service_id AS ServiceId,
                       s.service AS ServiceName,
                       sr.start_date AS StartDate,
                       sr.selected_days AS SelectedDays,
                       sr.from_time AS FromTime,
                       sr.to_time AS ToTime,
                       sr.status AS Status,
                       sr.notes AS Notes,
                       sr.groups_json AS GroupsJson,
                       sr.created_at AS CreatedAt
                FROM ServiceRequest sr
                JOIN `User` u ON sr.resident_id = u.user_id
                JOIN Service s ON sr.service_id = s.service_id
                LEFT JOIN Address a ON a.address_id = (
                    SELECT MAX(address_id) FROM Address WHERE user_id = u.user_id
                )
                WHERE sr.provider_id = @ProviderId
                ORDER BY sr.request_id DESC;
            ";
            var requests = await conn.QueryAsync(sql, new { ProviderId = providerId });
            return Ok(requests);
        }

        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                SELECT sr.request_id AS RequestId,
                       sr.resident_id AS ResidentId,
                       sr.provider_id AS ProviderId,
                       up.user_name AS ProviderName,
                       up.contact_no AS ProviderContact,
                       sr.service_id AS ServiceId,
                       s.service AS ServiceName,
                       sr.start_date AS StartDate,
                       sr.selected_days AS SelectedDays,
                       sr.from_time AS FromTime,
                       sr.to_time AS ToTime,
                       sr.status AS Status,
                       sr.notes AS Notes,
                       sr.groups_json AS GroupsJson,
                       sr.created_at AS CreatedAt
                FROM ServiceRequest sr
                JOIN ServiceProvider sp ON sr.provider_id = sp.provider_id
                JOIN `User` up ON sp.user_id = up.user_id
                JOIN Service s ON sr.service_id = s.service_id
                WHERE sr.resident_id = @ResidentId
                ORDER BY sr.request_id DESC;
            ";
            var requests = await conn.QueryAsync(sql, new { ResidentId = residentId });
            return Ok(requests);
        }

        [HttpPost("{requestId}/accept")]
        public async Task<IActionResult> AcceptRequest(int requestId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string getReqSql = @"
                SELECT sr.*, s.service AS ServiceName, sp.user_id AS ProviderUserId, up.user_name AS ProviderName
                FROM ServiceRequest sr
                JOIN Service s ON sr.service_id = s.service_id
                JOIN ServiceProvider sp ON sr.provider_id = sp.provider_id
                JOIN `User` up ON sp.user_id = up.user_id
                WHERE sr.request_id = @RequestId
                LIMIT 1;
            ";
            var req = await conn.QueryFirstOrDefaultAsync(getReqSql, new { RequestId = requestId });
            if (req == null) return NotFound(new { message = "Service request not found." });

            // An answered request can not be answered again (it would create a second subscription)
            if (!string.Equals((string)req.status, "PENDING", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = $"This request is already {((string)req.status).ToLowerInvariant()}." });
            }

            int providerId = (int)req.provider_id;
            List<RequestGroup> groups = ScheduleLogic.GroupsOfSubscription(
                (string?)req.selected_days, (string?)(req.from_time?.ToString()), (string?)(req.to_time?.ToString()), (string?)req.groups_json);

            // Capacity check (max 6 residents per hour) against the provider's other ACTIVE subscriptions
            var shifts = await _providers.GetShiftWindows(providerId);
            var existing = (await conn.QueryAsync(@"
                SELECT schedule, visit_time, visit_end_time, groups_json
                FROM Subscription WHERE provider_id = @providerId AND status = 'ACTIVE';", new { providerId }))
                .Select(r => (List<RequestGroup>)ScheduleLogic.GroupsOfSubscription((string?)r.schedule, (string?)(r.visit_time?.ToString()), (string?)(r.visit_end_time?.ToString()), (string?)r.groups_json))
                .ToList();
            var (hasRoom, _) = ScheduleLogic.CheckCapacity(groups, existing, shifts);
            if (!hasRoom)
            {
                return BadRequest(new
                {
                    message = "Cannot accept request. You have reached the maximum capacity of 6 residents for this 1-hour time slot (10 mins per resident)."
                });
            }

            // The daily rate comes from the provider's own price list x what the resident ordered
            var prices = await _providers.GetPriceMap(providerId);
            var (monthly, dailyRate, _) = ScheduleLogic.Estimate(groups, prices);
            // no invented price: if the provider has not priced the ordered items the rate stays 0 (shown as "price not set")

            var allDays = ScheduleLogic.AllDays(groups);
            var (outerFrom, outerTo) = ScheduleLogic.OuterWindow(groups);

            string sDate = DateTime.Today.ToString("yyyy-MM-dd");
            try { if (req.start_date != null) sDate = Convert.ToDateTime(req.start_date).ToString("yyyy-MM-dd"); } catch { }

            await conn.ExecuteAsync("UPDATE ServiceRequest SET status = 'ACCEPTED' WHERE request_id = @RequestId;", new { RequestId = requestId });

            int subId = await conn.ExecuteScalarAsync<int>(@"
                INSERT INTO Subscription
                (request_id, resident_id, provider_id, service_id, start_date, product_details, schedule, visit_time, visit_end_time, daily_rate, groups_json, status)
                VALUES
                (@RequestId, @ResidentId, @ProviderId, @ServiceId, @StartDate, @ProductDetails, @Schedule, @VisitTime, @VisitEndTime, @DailyRate, @GroupsJson, 'ACTIVE');
                SELECT LAST_INSERT_ID();", new
            {
                RequestId = requestId,
                ResidentId = (int)req.resident_id,
                ProviderId = providerId,
                ServiceId = (int)req.service_id,
                StartDate = sDate,
                ProductDetails = ScheduleLogic.Describe(groups),
                Schedule = string.Join(",", allDays.Select(ScheduleLogic.FullDayName)),
                VisitTime = ScheduleLogic.ToHms(outerFrom),
                VisitEndTime = ScheduleLogic.ToHms(outerTo),
                DailyRate = dailyRate,
                GroupsJson = ScheduleLogic.GroupsToJson(groups)
            });

            await conn.ExecuteAsync(@"
                INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                VALUES (@UserId, @Title, @Message, 'REQUEST', 0, NOW());", new
            {
                UserId = (int)req.resident_id,
                Title = "Service Request Accepted! 🎉",
                Message = $"{req.ProviderName} accepted your {req.ServiceName} request. Visit time: {ScheduleLogic.ToHms(outerFrom).Substring(0, 5)} - {ScheduleLogic.ToHms(outerTo).Substring(0, 5)}. Service is now active!"
            });

            return Ok(new { message = "Request accepted and subscription activated!", subscriptionId = subId, estimatedMonthly = monthly });
        }

        [HttpPost("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string getReqSql = @"
                SELECT sr.*, s.service AS ServiceName, up.user_name AS ProviderName
                FROM ServiceRequest sr
                JOIN Service s ON sr.service_id = s.service_id
                JOIN ServiceProvider sp ON sr.provider_id = sp.provider_id
                JOIN `User` up ON sp.user_id = up.user_id
                WHERE sr.request_id = @RequestId
                LIMIT 1;
            ";
            var req = await conn.QueryFirstOrDefaultAsync(getReqSql, new { RequestId = requestId });
            if (req == null) return NotFound(new { message = "Service request not found." });
            if (!string.Equals((string)req.status, "PENDING", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = $"This request is already {((string)req.status).ToLowerInvariant()}." });
            }

            await conn.ExecuteAsync("UPDATE ServiceRequest SET status = 'REJECTED' WHERE request_id = @RequestId;", new { RequestId = requestId });

            // Notify resident of rejection
            string notifSql = @"
                INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                VALUES (@UserId, @Title, @Message, 'REQUEST', 0, NOW());
            ";
            await conn.ExecuteAsync(notifSql, new
            {
                UserId = (int)req.resident_id,
                Title = "Service Request Rejected ❌",
                Message = $"{req.ProviderName} rejected your {req.ServiceName} request. You can search and send the request to another service provider."
            });

            return Ok(new { message = "Request rejected." });
        }
    }
}
