using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public class ServiceProviderRepository
    {
        private readonly SqlConnectionFactory _db;

        public ServiceProviderRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> Create(int userId, int serviceRadiusKm, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO ServiceProvider 
                (user_id, service_radius_km, service_id)
                VALUES 
                (@userId, @serviceRadiusKm, @serviceId);

                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { userId, serviceRadiusKm, serviceId });
        }

        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    sp.provider_id AS ProviderId,
                    sp.user_id AS UserId,
                    u.user_name AS UserName,
                    u.user_email AS UserEmail,
                    u.contact_no AS ContactNo,
                    sp.service_radius_km AS ServiceRadiusKm,
                    sp.service_id AS ServiceId,
                    s.service AS ServiceName,
                    sp.rating AS Rating
                FROM ServiceProvider sp
                INNER JOIN `User` u ON sp.user_id = u.user_id
                INNER JOIN Service s ON sp.service_id = s.service_id;
            ";
            return await conn.QueryAsync(query);
        }

        public async Task<dynamic?> GetById(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    sp.provider_id AS ProviderId,
                    sp.user_id AS UserId,
                    u.user_name AS UserName,
                    u.user_email AS UserEmail,
                    u.contact_no AS ContactNo,
                    sp.service_radius_km AS ServiceRadiusKm,
                    sp.service_id AS ServiceId,
                    s.service AS ServiceName,
                    sp.rating AS Rating
                FROM ServiceProvider sp
                INNER JOIN `User` u ON sp.user_id = u.user_id
                INNER JOIN Service s ON sp.service_id = s.service_id
                WHERE sp.provider_id = @providerId;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { providerId });
        }

        public async Task<dynamic?> GetByUserId(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    sp.provider_id AS ProviderId,
                    sp.user_id AS UserId,
                    u.user_name AS UserName,
                    u.user_email AS UserEmail,
                    u.contact_no AS ContactNo,
                    sp.service_radius_km AS ServiceRadiusKm,
                    sp.service_id AS ServiceId,
                    s.service AS ServiceName,
                    sp.rating AS Rating
                FROM ServiceProvider sp
                INNER JOIN `User` u ON sp.user_id = u.user_id
                INNER JOIN Service s ON sp.service_id = s.service_id
                WHERE sp.user_id = @userId;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { userId });
        }

        public async Task<IEnumerable<dynamic>> GetByServiceId(int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT 
                    sp.provider_id AS ProviderId,
                    sp.user_id AS UserId,
                    u.user_name AS UserName,
                    u.user_email AS UserEmail,
                    u.contact_no AS ContactNo,
                    sp.service_radius_km AS ServiceRadiusKm,
                    sp.service_id AS ServiceId,
                    s.service AS ServiceName,
                    sp.rating AS Rating
                FROM ServiceProvider sp
                INNER JOIN `User` u ON sp.user_id = u.user_id
                INNER JOIN Service s ON sp.service_id = s.service_id
                WHERE sp.service_id = @serviceId;
            ";
            return await conn.QueryAsync(query, new { serviceId });
        }

        // The SERVICE of a provider is fixed when he signs up (milk / garbage / newspaper) and can not be changed later,
        // because his products, prices and the residents he serves all belong to that service. Only the radius changes here.
        public async Task<int> Update(int userId, int serviceRadiusKm, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE ServiceProvider
                SET service_radius_km = @serviceRadiusKm
                WHERE user_id = @userId;
            ";
            return await conn.ExecuteAsync(query, new { userId, serviceRadiusKm });
        }

        public async Task<int> Delete(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM ServiceProvider WHERE provider_id = @providerId;";
            return await conn.ExecuteAsync(query, new { providerId });
        }

        public async Task<IEnumerable<dynamic>> GetNearbyProviders(int userId, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string residentCoordSql = @"
                SELECT latitude, longitude 
                FROM Address 
                WHERE user_id = @userId 
                ORDER BY address_id DESC 
                LIMIT 1;
            ";

            var residentCoord = await conn.QueryFirstOrDefaultAsync(residentCoordSql, new { userId });
            if (residentCoord == null) return Enumerable.Empty<dynamic>();

            decimal resLat = (decimal)residentCoord.latitude;
            decimal resLon = (decimal)residentCoord.longitude;

            string query = @"
                SELECT 
                    sp.provider_id AS ProviderId,
                    sp.user_id AS UserId,
                    u.user_name AS UserName,
                    u.contact_no AS ContactNo,
                    sp.service_radius_km AS ServiceRadiusKm,
                    s.service AS ServiceName,
                    a.latitude AS Latitude,
                    a.longitude AS Longitude,
                    a.area AS Area,
                    (6371 * 2 * ASIN(SQRT(
                        POWER(SIN(RADIANS(a.latitude - @ResLat) / 2), 2) +
                        COS(RADIANS(@ResLat)) * COS(RADIANS(a.latitude)) *
                        POWER(SIN(RADIANS(a.longitude - @ResLon) / 2), 2)
                    ))) AS DistanceKm
                FROM ServiceProvider sp
                INNER JOIN `User` u ON sp.user_id = u.user_id
                INNER JOIN Service s ON sp.service_id = s.service_id
                INNER JOIN (
                    SELECT a1.*
                    FROM Address a1
                    INNER JOIN (
                        SELECT user_id, MAX(address_id) AS max_id
                        FROM Address
                        GROUP BY user_id
                    ) a2 ON a1.user_id = a2.user_id AND a1.address_id = a2.max_id
                ) a ON sp.user_id = a.user_id
                WHERE sp.service_id = @serviceId
                HAVING DistanceKm <= sp.service_radius_km
                ORDER BY DistanceKm ASC;
            ";

            return await conn.QueryAsync(query, new { ResLat = resLat, ResLon = resLon, serviceId });
        }

        // ========================================================================
        // 📌 SMART SEARCH.  Returns only the providers who can REALLY serve the request:
        //    - the resident is inside the provider's service radius (distance in km),
        //    - for every day group: provider works on all its days AND at that time (his shifts),
        //    - for every day group: provider sells all the wanted products (ProviderPrice),
        //    - provider still has a free 1-hour slot (max 6 residents).
        //    Each result also carries the provider's price list and a price estimate for THIS request.
        // ========================================================================
        public async Task<(bool residentFound, IEnumerable<dynamic> providers)> FindProviders(
            int residentId,
            string serviceType,
            List<RequestGroup> groups)
        {
            using IDbConnection conn = _db.CreateConnection();

            var resCoord = await conn.QueryFirstOrDefaultAsync(@"
                SELECT latitude, longitude
                FROM Address
                WHERE user_id = @residentId
                ORDER BY address_id DESC
                LIMIT 1;", new { residentId });
            if (resCoord == null) return (false, Enumerable.Empty<dynamic>());

            decimal resLat = (decimal)resCoord.latitude;
            decimal resLon = (decimal)resCoord.longitude;

            groups = ScheduleLogic.NormalizeGroups(groups);
            if (groups.Count == 0) return (true, Enumerable.Empty<dynamic>());

            // Haversine in SQL. (The old acos() formula returned NULL when resident and provider were at the SAME
            // point - e.g. when testing on one laptop - and the provider silently disappeared from the search.)
            string providerSql = @"
                SELECT * FROM (
                    SELECT
                        sp.provider_id,
                        u.user_id,
                        u.user_name,
                        u.user_email,
                        u.contact_no,
                        s.service_id,
                        s.service AS service_type,
                        sp.service_radius_km,
                        sp.rating,
                        a.area,
                        a.address_line,
                        a.latitude,
                        a.longitude,
                        (6371 * 2 * ASIN(SQRT(
                            POWER(SIN(RADIANS(a.latitude - @ResLat) / 2), 2) +
                            COS(RADIANS(@ResLat)) * COS(RADIANS(a.latitude)) *
                            POWER(SIN(RADIANS(a.longitude - @ResLon) / 2), 2)
                        ))) AS distance
                    FROM ServiceProvider sp
                    INNER JOIN `User` u ON sp.user_id = u.user_id
                    INNER JOIN Service s ON sp.service_id = s.service_id
                    INNER JOIN Address a ON a.address_id = (
                        SELECT MAX(address_id) FROM Address WHERE user_id = u.user_id
                    )
                    WHERE u.role = 'PROVIDER'
                      AND u.user_id <> @residentId
                      AND (
                        LOWER(s.service) = LOWER(@serviceType)
                        OR CAST(s.service_id AS CHAR) = @serviceType
                        OR (LOWER(@serviceType) IN ('milkman', 'milk delivery', 'milk') AND s.service_id = 1)
                        OR (LOWER(@serviceType) IN ('newspaper', 'newspaper boy', 'newspaper collector') AND s.service_id = 3)
                        OR (LOWER(@serviceType) IN ('garbage collector', 'garbage', 'waste collection') AND s.service_id = 2)
                      )
                ) t
                WHERE t.distance <= t.service_radius_km
                ORDER BY t.distance ASC;";

            var nearbyCandidates = (await conn.QueryAsync(providerSql, new { ResLat = resLat, ResLon = resLon, serviceType, residentId })).ToList();
            if (!nearbyCandidates.Any()) return (true, Enumerable.Empty<dynamic>());

            var ids = nearbyCandidates.Select(c => (int)c.provider_id).Distinct().ToList();

            var shiftRows = (await conn.QueryAsync("SELECT provider_id, start_time, end_time, days FROM Shift WHERE provider_id IN @ids;", new { ids })).ToList();
            var priceRows = (await conn.QueryAsync(@"
                SELECT pp.provider_id, p.product_id, p.product_name, p.unit, pp.price
                FROM ProviderPrice pp JOIN Product p ON p.product_id = pp.product_id
                WHERE pp.provider_id IN @ids;", new { ids })).ToList();
            var subRows = (await conn.QueryAsync(@"
                SELECT provider_id, schedule, visit_time, visit_end_time, groups_json
                FROM Subscription WHERE provider_id IN @ids AND status = 'ACTIVE';", new { ids })).ToList();

            var matched = new List<dynamic>();

            foreach (var candidate in nearbyCandidates)
            {
                int provId = (int)candidate.provider_id;
                bool garbage = ScheduleLogic.IsGarbageService((string)candidate.service_type);

                // ---- his shifts -------------------------------------------------------------------------
                var shifts = shiftRows.Where(r => (int)r.provider_id == provId).Select(r => new ShiftWindow
                {
                    Days = ScheduleLogic.ExpandDays((string?)r.days),
                    Start = (TimeSpan)r.start_time,
                    End = (TimeSpan)r.end_time,
                }).ToList();
                if (shifts.Count == 0) continue;                       // a provider who never saved his days/times can not be booked

                // ---- the products he sells ---------------------------------------------------------------
                var prices = new Dictionary<string, decimal>();
                var priceList = new List<object>();
                foreach (var r in priceRows.Where(r => (int)r.provider_id == provId))
                {
                    prices[ScheduleLogic.NormalizeProduct((string)r.product_name)] = Convert.ToDecimal(r.price);
                    priceList.Add(new { productId = (int)r.product_id, productName = (string)r.product_name, unit = (string)r.unit, price = Convert.ToDecimal(r.price) });
                }

                bool ok = true;
                foreach (var g in groups)
                {
                    TryParseTime(g.From, out TimeSpan gFrom);
                    TryParseTime(g.To, out TimeSpan gTo);

                    // 1 + 2: every day of the group must be inside one of his shifts
                    foreach (var day in g.Days)
                        if (!ScheduleLogic.ShiftsCover(shifts, day, gFrom, gTo)) { ok = false; break; }
                    if (!ok) break;

                    // 3: every wanted product must be sold by him (garbage collection is the service itself)
                    if (!garbage)
                        foreach (var item in g.Items)
                            if (!prices.ContainsKey(ScheduleLogic.NormalizeProduct(item.ProductName))) { ok = false; break; }
                    if (!ok) break;
                }
                if (!ok) continue;

                // ---- capacity (max 6 residents per hour) ------------------------------------------------
                var existing = subRows.Where(r => (int)r.provider_id == provId)
                    .Select(r => (List<RequestGroup>)ScheduleLogic.GroupsOfSubscription((string?)r.schedule, (string?)(r.visit_time?.ToString()), (string?)(r.visit_end_time?.ToString()), (string?)r.groups_json))
                    .ToList();
                var (hasRoom, free) = ScheduleLogic.CheckCapacity(groups, existing, shifts);
                if (!hasRoom) continue;

                var (monthly, daily, lines) = ScheduleLogic.Estimate(groups, prices);

                var dict = (IDictionary<string, object>)candidate;
                dict["slots_available"] = free;
                dict["slots_booked"] = ScheduleLogic.MaxResidentsPerHour - free;
                dict["max_capacity"] = ScheduleLogic.MaxResidentsPerHour;
                dict["price_list"] = priceList;
                dict["price_lines"] = lines;
                dict["estimated_monthly"] = monthly;
                dict["estimated_daily_rate"] = daily;
                matched.Add(candidate);
            }

            return (true, matched);
        }

        // ========================================================================
        // 📦 PRODUCTS A PROVIDER SELLS (ProviderPrice)
        // ========================================================================
        /// <summary>Every product of the provider's service, with offered = true/false and his price.</summary>
        public async Task<IEnumerable<dynamic>> GetProductCatalog(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            return await conn.QueryAsync(@"
                SELECT p.product_id AS ProductId,
                       p.product_name AS ProductName,
                       p.unit AS Unit,
                       p.language AS Language,
                       CASE WHEN pp.price_id IS NULL THEN 0 ELSE 1 END AS Offered,
                       pp.price AS Price
                FROM ServiceProvider sp
                JOIN Product p ON p.service_id = sp.service_id
                LEFT JOIN ProviderPrice pp ON pp.product_id = p.product_id AND pp.provider_id = sp.provider_id
                WHERE sp.provider_id = @providerId
                ORDER BY p.product_id;", new { providerId });
        }

        /// <summary>
        /// Replaces the provider's product list. Only products of HIS OWN service are accepted
        /// (a milkman can never sell newspapers). Returns the number of products saved, or -1 when a product is not his.
        /// </summary>
        public async Task<(int saved, string? error)> SaveProducts(int providerId, IEnumerable<(string name, decimal price)> products)
        {
            using IDbConnection conn = _db.CreateConnection();
            var allowed = (await conn.QueryAsync(@"
                SELECT p.product_id, p.product_name
                FROM ServiceProvider sp JOIN Product p ON p.service_id = sp.service_id
                WHERE sp.provider_id = @providerId;", new { providerId })).ToList();
            if (!allowed.Any()) return (0, "Provider not found.");

            var chosen = new List<(int productId, decimal price)>();
            foreach (var (name, price) in products)
            {
                string key = ScheduleLogic.NormalizeProduct(name);
                var hit = allowed.FirstOrDefault(a => ScheduleLogic.NormalizeProduct((string)a.product_name) == key);
                if (hit == null) return (0, $"'{name}' is not a product of your service.");
                if (price < 0) return (0, $"Price of '{name}' can not be negative.");
                chosen.Add(((int)hit.product_id, price));
            }

            conn.Open();
            using var tx = conn.BeginTransaction();
            var allowedIds = allowed.Select(a => (int)a.product_id).ToList();
            await conn.ExecuteAsync("DELETE FROM ProviderPrice WHERE provider_id = @providerId AND product_id IN @allowedIds AND product_id NOT IN @keep;",
                new { providerId, allowedIds, keep = chosen.Count > 0 ? chosen.Select(c => c.productId).ToList() : new List<int> { -1 } }, tx);
            foreach (var c in chosen)
                await conn.ExecuteAsync(@"INSERT INTO ProviderPrice (provider_id, product_id, price) VALUES (@providerId, @productId, @price)
                                          ON DUPLICATE KEY UPDATE price = @price;",
                    new { providerId, productId = c.productId, price = c.price }, tx);
            tx.Commit();
            return (chosen.Count, null);
        }

        /// <summary>provider_id -> normalized product name -> price (used when a request is accepted).</summary>
        public async Task<Dictionary<string, decimal>> GetPriceMap(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            var rows = await conn.QueryAsync(@"
                SELECT p.product_name, pp.price FROM ProviderPrice pp JOIN Product p ON p.product_id = pp.product_id
                WHERE pp.provider_id = @providerId;", new { providerId });
            var map = new Dictionary<string, decimal>();
            foreach (var r in rows) map[ScheduleLogic.NormalizeProduct((string)r.product_name)] = Convert.ToDecimal(r.price);
            return map;
        }

        public async Task<List<ShiftWindow>> GetShiftWindows(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            var rows = await conn.QueryAsync("SELECT start_time, end_time, days FROM Shift WHERE provider_id = @providerId;", new { providerId });
            return rows.Select(r => new ShiftWindow { Days = ScheduleLogic.ExpandDays((string?)r.days), Start = (TimeSpan)r.start_time, End = (TimeSpan)r.end_time }).ToList();
        }

        /// <summary>Providers (other than this one) within THIS provider's own service radius - the people he can pick as alternates.</summary>
        public async Task<IEnumerable<dynamic>> GetNearbyProvidersForAlternate(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                SELECT * FROM (
                    SELECT u.user_id AS UserId,
                           u.user_name AS Name,
                           u.contact_no AS Phone,
                           CONCAT_WS(', ', a.address_line, a.area, a.city) AS Address,
                           s.service AS ServiceName,
                           (s.service_id = mysp.service_id) AS SameService,
                           sp.rating AS Rating,
                           i.status AS InvitationStatus,
                           ROUND(6371 * 2 * ASIN(SQRT(
                               POWER(SIN(RADIANS(a.latitude - mya.latitude) / 2), 2) +
                               COS(RADIANS(mya.latitude)) * COS(RADIANS(a.latitude)) *
                               POWER(SIN(RADIANS(a.longitude - mya.longitude) / 2), 2)
                           )), 2) AS DistanceKm,
                           mysp.service_radius_km AS RadiusKm
                    FROM ServiceProvider mysp
                    JOIN Address mya ON mya.address_id = (SELECT MAX(address_id) FROM Address WHERE user_id = mysp.user_id)
                    JOIN ServiceProvider sp ON sp.user_id <> mysp.user_id
                    JOIN `User` u ON u.user_id = sp.user_id AND u.role = 'PROVIDER'
                    JOIN Service s ON s.service_id = sp.service_id
                    JOIN Address a ON a.address_id = (SELECT MAX(address_id) FROM Address WHERE user_id = u.user_id)
                    LEFT JOIN AlternateInvitation i ON i.requester_id = mysp.user_id AND i.invitee_id = u.user_id
                    WHERE mysp.user_id = @userId
                ) t
                WHERE t.DistanceKm <= t.RadiusKm
                ORDER BY t.SameService DESC, t.DistanceKm ASC
                LIMIT 50;";
            return await conn.QueryAsync(sql, new { userId });
        }

        public static bool TryParseTime(string? input, out TimeSpan time) => ScheduleLogic.TryParseTime(input, out time);

        public static bool Overlaps(TimeSpan shiftStart, TimeSpan shiftEnd, TimeSpan reqFrom, TimeSpan reqTo)
            => ScheduleLogic.OverlapMinutes(shiftStart, shiftEnd, reqFrom, reqTo) > 0;

        public static bool ShiftMatchesDay(string shiftDays, string requestedDay) => ScheduleLogic.DayMatches(shiftDays, requestedDay);

        public static bool DayMatches(string scheduleDays, string requestedDay) => ScheduleLogic.DayMatches(scheduleDays, requestedDay);
    }
}
