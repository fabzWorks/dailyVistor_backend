using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 💳 PAYMENT REPOSITORY
    // Calculates monthly billing: Total Payment = Present Days × Daily Rate
    // ============================================================================
    public class PaymentRepository
    {
        private readonly SqlConnectionFactory _db;
        private readonly ServiceProviderRepository _providers;

        public PaymentRepository(SqlConnectionFactory db, ServiceProviderRepository providers)
        {
            _db = db;
            _providers = providers;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Calculates or gets monthly bill (Present Days × Daily Rate).
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: The subscription to bill.
        //    - billingMonth: e.g. "2026-02".
        // 💾 WHAT IT SAVES: Nothing (Calculates dynamically from Attendance table).
        // 📤 WHAT IT RETURNS: Object with PresentDays, DailyRate, and TotalAmount.
        // ========================================================================
        public async Task<dynamic?> GetOrCalculateMonthlyPayment(int subscriptionId, string billingMonth)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. Check if payment was already recorded and paid
            string existingSql = @"
                SELECT payment_id AS PaymentId, 
                       subscription_id AS SubscriptionId,
                       billing_month AS BillingMonth, 
                       present_days AS PresentDays,
                       daily_rate AS DailyRate, 
                       total_amount AS TotalAmount,
                       status AS Status, 
                       payment_method AS PaymentMethod,
                       payment_date AS PaymentDate, 
                       confirmed_by_provider AS ConfirmedByProvider,
                       created_at AS CreatedAt
                FROM Payment
                WHERE subscription_id = @subscriptionId AND billing_month = @billingMonth;
            ";
            var existing = await conn.QueryFirstOrDefaultAsync(existingSql, new { subscriptionId, billingMonth });
            if (existing != null) return existing;

            // 2. The subscription: what was ordered on which day (groups_json) and the provider's own prices
            var sub = await conn.QueryFirstOrDefaultAsync(@"
                SELECT provider_id, daily_rate, schedule, visit_time, visit_end_time, groups_json
                FROM Subscription WHERE subscription_id = @subscriptionId;", new { subscriptionId });
            if (sub == null) return null;

            decimal fallbackRate = Convert.ToDecimal(sub.daily_rate ?? 0m);
            var groups = ScheduleLogic.GroupsOfSubscription(
                (string?)sub.schedule, (string?)(sub.visit_time?.ToString()), (string?)(sub.visit_end_time?.ToString()), (string?)sub.groups_json);
            var prices = await _providers.GetPriceMap((int)sub.provider_id);

            // 3. Every day the provider was PRESENT this month is billed with THAT weekday's own order
            //    (Monday = milk, Tuesday = ghee ... each has its own price), not one flat number.
            var presentDates = (await conn.QueryAsync<DateTime>(@"
                SELECT attendance_date FROM Attendance
                WHERE subscription_id = @subscriptionId AND status = 'PRESENT'
                  AND DATE_FORMAT(attendance_date, '%Y-%m') = @billingMonth;", new { subscriptionId, billingMonth })).ToList();

            int presentDays = presentDates.Count;
            decimal totalAmount = 0;
            foreach (var date in presentDates)
            {
                string day = date.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);   // Mon, Tue ...
                decimal rate = 0;
                foreach (var g in groups.Where(x => x.Days.Any(d => string.Equals(d, day, StringComparison.OrdinalIgnoreCase))))
                    foreach (var item in g.Items)
                        if (prices.TryGetValue(ScheduleLogic.NormalizeProduct(item.ProductName), out decimal unit))
                            rate += item.Quantity * unit;
                if (rate <= 0) rate = fallbackRate;
                totalAmount += rate;
            }
            totalAmount = Math.Round(totalAmount, 2);
            decimal dailyRate = presentDays > 0 ? Math.Round(totalAmount / presentDays, 2) : fallbackRate;

            return new
            {
                SubscriptionId = subscriptionId,
                BillingMonth = billingMonth,
                PresentDays = presentDays,
                DailyRate = dailyRate,
                TotalAmount = totalAmount,
                Status = "PENDING",
                PaymentMethod = "CASH",
                ConfirmedByProvider = false
            };
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Confirms payment for a month (Cash or Online).
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId, billingMonth, amount, presentDays, dailyRate, method ('CASH'/'ONLINE').
        // 💾 WHAT IT SAVES: Saves a 'PAID' record into the Payment table.
        // 📤 WHAT IT RETURNS: Number of rows affected (1).
        // ========================================================================
        public async Task<int> ConfirmPayment(int subscriptionId, string billingMonth, decimal amount, int presentDays, decimal dailyRate, string method)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO Payment 
                    (subscription_id, billing_month, present_days, daily_rate, total_amount, status, payment_method, payment_date, confirmed_by_provider)
                VALUES 
                    (@subscriptionId, @billingMonth, @presentDays, @dailyRate, @amount, 'PAID', @method, CURDATE(), 1)
                ON DUPLICATE KEY UPDATE 
                    status = 'PAID',
                    payment_method = @method,
                    payment_date = CURDATE(),
                    confirmed_by_provider = 1;
            ";

            return await conn.ExecuteAsync(sql, new { subscriptionId, billingMonth, presentDays, dailyRate, amount, method });
        }
    }
}
