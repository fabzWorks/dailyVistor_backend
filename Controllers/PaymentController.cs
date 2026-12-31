// Monthly bills, unpaid balances aur payment confirmation ke API routes.

using Microsoft.EntityFrameworkCore;
using System.Globalization;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Formula: Total Payment = Present Days × Daily Rate
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/payments")]
    public partial class PaymentController : ControllerBase
    {

        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public PaymentController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER

        // SEARCH ID: PAYMENT_MONTHLY
        // Billing month ki attendance aur rate ke mutabiq total payment deta hai.
        // Frontend: Resident Home Deliveries / Service Detail, Visitor's Resident Record Detail.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/payment/subscription/{subscriptionId}
        // Endpoint: GET /api/payments/subscription/{subscriptionId}
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetMonthlyPayment(int subscriptionId, string? billingMonth = null)
        {
        try
        {
            if (string.IsNullOrWhiteSpace(billingMonth))
            {
                billingMonth = _context.Clock.Now.ToString("yyyy-MM");
            }

            var payment = await GetOrCalculateMonthlyPayment(subscriptionId, billingMonth);
            if (payment == null)
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(payment);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_MONTHLY

        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_CONFIRM_PAYMENT
        // Provider confirmation flow se outstanding payment confirm karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/payment/confirm
        // Endpoint: POST /api/payments/confirm
        public async Task<IActionResult> ConfirmPayment(
            int subscriptionId,
            string billingMonth,
            decimal amount,
            int presentDays,
            decimal dailyRate,
            string method = "CASH")
        {
        try
        {
            int rows = await ProviderConfirmPayment(subscriptionId, "CONFIRM");
            if (rows <= 0)
            {
                return BadRequest(new { message = "Payment confirmation failed." });
            }
            return Ok(new { message = "Payment confirmed successfully!" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_CONFIRM_PAYMENT

        // SEARCH ID: PAYMENT_OUTSTANDING
        // Outstanding balance aur payment request status deta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/payment/subscription/{subscriptionId}/unpaid
        // Endpoint: GET /api/payments/subscription/{subscriptionId}/unpaid
        [HttpGet("subscription/{subscriptionId}/unpaid")]
        public async Task<IActionResult> GetUnpaidSummary(int subscriptionId)
        {
        try
        {
            var summary = await GetUnpaidSummaryPayment(subscriptionId);
            if (summary == null)
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(summary);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_OUTSTANDING

        [HttpGet("subscription/{subscriptionId}/history")]
        public async Task<IActionResult> GetPaymentHistory(int subscriptionId)
        {
        try
        {
            var subscription = await _context.Subscriptions.AsNoTracking()
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => new { row.BillingCycle })
                .FirstOrDefaultAsync();
            if (subscription == null) return NotFound(new { message = "Subscription not found." });

            var history = await _context.Payments.AsNoTracking()
                .Where(row => row.SubscriptionId == subscriptionId)
                .OrderByDescending(row => row.PaymentDate ?? row.CreatedAt)
                .ThenByDescending(row => row.PaymentId)
                .Select(row => new
                {
                    row.PaymentId,
                    BillingPeriod = row.BillingMonth,
                    BillingCycle = subscription.BillingCycle,
                    row.PresentDays,
                    row.DailyRate,
                    row.TotalAmount,
                    row.Status,
                    row.PaymentMethod,
                    row.PaymentDate,
                    row.ConfirmedByProvider
                })
                .ToListAsync();
            return Ok(history);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // SEARCH ID: PAYMENT_REQUEST
        // Provider ka payment amount aur request status save karta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/payment/request
        // Endpoint: POST /api/payments/request
        [HttpPost("request")]
        public async Task<IActionResult> RequestPayment([FromBody] System.Text.Json.JsonElement body)
        {
        try
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0)
            {
                return BadRequest(new { message = "Valid subscriptionId is required." });
            }

            decimal amount = 0m;
            if (body.TryGetProperty("amount", out var aProp))
            {
                if (aProp.ValueKind == System.Text.Json.JsonValueKind.Number)
                {
                    amount = aProp.GetDecimal();
                }
                else if (decimal.TryParse(aProp.GetString(), out var aParsed))
                {
                    amount = aParsed;
                }
            }

            if (amount <= 0m)
            {
                return BadRequest(new { message = "Payment amount must be greater than zero." });
            }

            int rows = await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.PaymentRequestStatus, "REQUESTED")
                    .SetProperty(row => row.PaymentRequestedAmount, amount)
                    .SetProperty(row => row.PaymentRequestedAt, _context.Clock.Now));
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(new { message = $"Payment request for Rs. {amount} sent to resident." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_REQUEST

        // SEARCH ID: PAYMENT_RESIDENT_SUBMIT
        // Resident ki payment report confirmation ke liye save karta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/payment/resident-pay
        // Endpoint: POST /api/payments/resident-pay
        [HttpPost("resident-pay")]
        // Resident ki payment report provider ki confirmation ke liye record karta hai.
        public async Task<IActionResult> ResidentPay([FromBody] System.Text.Json.JsonElement body)
        {
        try
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0)
            {
                return BadRequest(new { message = "Valid subscriptionId is required." });
            }

            // Handshake step 1: jo raqam resident bhejta hai woh yahin fix hoti hai.
            var current = await _context.Subscriptions.FirstOrDefaultAsync(row => row.SubscriptionId == subscriptionId);
            if (current == null) return NotFound(new { message = "Subscription not found" });
            if (current.PaymentRequestStatus == "PAID_PENDING_CONFIRMATION") return Ok(new { message = "Payment is already waiting for confirmation." });
            decimal due = (await GetUnpaidSummaryPayment(subscriptionId))?.UnpaidAmount ?? 0m;
            if (due <= 0m) return BadRequest(new { message = "There is no payment due." });
            decimal sending = current.PaymentRequestedAmount > 0m ? (decimal)current.PaymentRequestedAmount : due;
            DateTime sentAt = _context.Clock.Now;
            await _context.Subscriptions.Where(row => row.SubscriptionId == subscriptionId).ExecuteUpdateAsync(u => u
                .SetProperty(row => row.PaymentRequestedAmount, sending)
                .SetProperty(row => row.PaymentRequestedAt, sentAt));
            await _context.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Notification (user_id, title, message, type) SELECT p.user_id, 'Confirm cash payment', CONCAT('Resident sent Rs. ', {sending}, '. Confirm when received.'), 'PAYMENT' FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id WHERE s.subscription_id={subscriptionId}");
            int rows = await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.PaymentRequestStatus, "PAID_PENDING_CONFIRMATION"));
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(new { message = "Payment marked as paid by resident. Waiting for provider confirmation." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_RESIDENT_SUBMIT

        // SEARCH ID: PAYMENT_PROVIDER_CONFIRM
        // Provider ka payment receive ya reject karne ka action save karta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/payment/provider-confirm
        // Endpoint: POST /api/payments/provider-confirm
        [HttpPost("provider-confirm")]
        // Provider ka payment receive ya reject karne ka jawab save karta hai.
        public async Task<IActionResult> ProviderConfirm([FromBody] System.Text.Json.JsonElement body)
        {
        try
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0)
            {
                return BadRequest(new { message = "Valid subscriptionId is required." });
            }

            string action = body.TryGetProperty("action", out var actProp) ? (actProp.GetString() ?? "CONFIRM") : "CONFIRM";

            // Handshake step 2: resident ke bheje baghair confirm nahi ho sakta.
            if (!await _context.Subscriptions.AnyAsync(s => s.SubscriptionId == subscriptionId && s.PaymentRequestStatus == "PAID_PENDING_CONFIRMATION"))
                return Conflict(new { message = "No payment is waiting for confirmation." });
            int rows = await ProviderConfirmPayment(subscriptionId, action);
            if (rows > 0)
            {
                string result = action.ToUpperInvariant() is "CONFIRM" or "APPROVE" or "ACCEPT" ? "Payment confirmed by provider." : "Provider did not receive your payment. Please send again.";
                await _context.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Notification (user_id, title, message, type) SELECT resident_id, 'Payment update', {result}, 'PAYMENT' FROM Subscription WHERE subscription_id={subscriptionId}");
            }
            if (rows == 0)
            {
                return BadRequest(new { message = "No pending payment or outstanding balance to confirm." });
            }
            return Ok(new { message = $"Payment confirmation '{action}' processed successfully." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_PROVIDER_CONFIRM

        // SEARCH ID: PAYMENT_MONTHLY
        // Month ki date-wise attendance aur product totals ka breakdown deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/payment/subscription/{subscriptionId}/breakdown
        // Endpoint: GET /api/payments/subscription/{subscriptionId}/breakdown
        public async Task<IActionResult> GetMonthlyBreakdown(int subscriptionId, [FromQuery] int? year = null, [FromQuery] int? month = null)
        {
        try
        {
            int y = year ?? _context.Clock.Now.Year;
            int m = month ?? _context.Clock.Now.Month;
            var data = await GetMonthlyBreakdownPayment(subscriptionId, y, m);
            if (data == null)
            {
                return NotFound(new { message = "Subscription not found." });
            }
            return Ok(data);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_MONTHLY

        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_READ_SUBSCRIPTION_ID
        // Payment request se subscription ID parhta hai.
        // Endpoint: Backend helper.
        private static int ReadSubscriptionId(System.Text.Json.JsonElement body)
        {
            if (body.TryGetProperty("subscriptionId", out var prop) || body.TryGetProperty("SubscriptionId", out prop))
            {
                if (prop.ValueKind == System.Text.Json.JsonValueKind.Number)
                {
                    return prop.GetInt32();
                }
                if (int.TryParse(prop.GetString(), out int id))
                {
                    return id;
                }
            }
            return 0;
        }
        // SEARCH ID: BACKEND_PAYMENT_CONTROLLER_PAYMENT_CONTROLLER_READ_SUBSCRIPTION_ID

        // 📌 WHAT THIS FUNCTION DOES: Calculates or gets monthly bill (Present Days × Daily Rate).
        //    - subscriptionId: The subscription to bill.
        //    - billingMonth: e.g. "2026-02".
        // 💾 WHAT IT SAVES: Nothing (Calculates dynamically from Attendance table).
        // 📤 WHAT IT RETURNS: Object with PresentDays, DailyRate, and TotalAmount.
        // Monthly payment record parhta hai ya attendance se total banata hai.
        // Endpoint: Backend helper.
        private async Task<dynamic?> GetOrCalculateMonthlyPayment(int subscriptionId, string billingMonth)
        {

            // 1. Check if payment was already recorded and paid

            var existing = (dynamic?)await _context.Payments
                .Where(row => row.SubscriptionId == subscriptionId && row.BillingMonth == billingMonth)
                .Select(row => new
                {
                    PaymentId = row.PaymentId,
                    SubscriptionId = row.SubscriptionId,
                    BillingMonth = row.BillingMonth,
                    PresentDays = row.PresentDays,
                    DailyRate = row.DailyRate,
                    TotalAmount = row.TotalAmount,
                    Status = row.Status,
                    PaymentMethod = row.PaymentMethod,
                    PaymentDate = row.PaymentDate,
                    ConfirmedByProvider = row.ConfirmedByProvider,
                    CreatedAt = row.CreatedAt
                })
                .FirstOrDefaultAsync();
            if (existing != null)
            {
                return existing;
            }

            // 2. Step 1: Get the daily rate from Subscription table

            decimal dailyRate = await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => row.DailyRate)
                .FirstOrDefaultAsync();

            // 3. Step 2: Count how many days the provider was PRESENT this month
            int presentDays = 0;
            if (DateTime.TryParseExact(billingMonth, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                presentDays = await _context.AttendanceRecords.CountAsync(a =>
                    a.SubscriptionId == subscriptionId && a.Status == "PRESENT"
                    && a.AttendanceDate.Year == month.Year && a.AttendanceDate.Month == month.Month);
            }

            // 4. Step 3: Multiply in C#: Total = Present Days * Daily Rate
            decimal totalAmount = presentDays * dailyRate;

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

        // 📌 WHAT THIS FUNCTION DOES: Calculates unpaid balance from present days since last payment date
        // Subscription ki unpaid deliveries aur remaining amount nikalta hai.
        // Endpoint: Backend helper.
        internal async Task<UnpaidSummaryResult?> GetUnpaidSummaryPayment(int subscriptionId)
        {

            var sub = (dynamic?)await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => new
                {
                    DailyRate = row.DailyRate,
                    BillingCycle = row.BillingCycle,
                    StartDate = row.StartDate,
                    LastPaymentDate = row.LastPaymentDate,
                    PaymentRequestStatus = (row.PaymentRequestStatus ?? "NONE"),
                    PaymentRequestedAmount = (row.PaymentRequestedAmount ?? 0.00m),
                    PaymentRequestedAt = row.PaymentRequestedAt
                })
                .FirstOrDefaultAsync();
            if (sub == null)
            {
                return null;
            }

            decimal dailyRate = (decimal)sub.DailyRate;
            DateTime? subStartDate = sub.StartDate != null ? (DateTime?)Convert.ToDateTime(sub.StartDate) : null;
            string billingCycle = ((string?)sub.BillingCycle ?? "MONTHLY").ToUpperInvariant();
            var period = GetBillingWindow(billingCycle, subStartDate ?? _context.Clock.Today, _context.Clock.Today);
            DateTime? lastDate = sub.LastPaymentDate != null ? (DateTime?)sub.LastPaymentDate : null;

            // Step 1: Query unbilled attendance rows, explicitly excluding skipped days
            int unpaidDays = await BillableAttendance(subscriptionId)
                .CountAsync(a => lastDate == null || a.AttendanceDate > lastDate);
            // Robust, contract-based billing: each attended day is billed at the contracted dailyRate.
            // Quantity is preserved in Attendance for display and delivery history, but avoids mixing
            // unit types (e.g. 1 visit vs 3 litres) into the daily price formula.
            decimal grossUnpaid = unpaidDays * dailyRate;

            // Step 2: Calculate unapplied credit only for payments within the active subscription period
            // (ignore historical pre-start_date settled monthly invoices so they never wipe current dues).
            decimal totalPaidEver = await TotalPaid(subscriptionId, subStartDate);

            int settledDays = await _context.AttendanceRecords
                .Where(row => row.SubscriptionId == subscriptionId && row.Status == "PRESENT" && (row.IsSkipped == null || row.IsSkipped == false) && (lastDate != null && row.AttendanceDate <= lastDate))
                .CountAsync();

            decimal moneyConsumed = settledDays * dailyRate;
            decimal unappliedCredit = Math.Max(0.00m, totalPaidEver - moneyConsumed);

            decimal unpaidAmount = grossUnpaid - unappliedCredit;
            if (unpaidAmount < 0m)
            {
                unpaidAmount = 0m;
            }

            int currentPeriodDays = await BillableAttendance(subscriptionId).CountAsync(a =>
                a.AttendanceDate >= period.Start && a.AttendanceDate <= period.End);

            return new UnpaidSummaryResult
            {
                SubscriptionId = subscriptionId,
                BillingCycle = billingCycle,
                BillingPeriod = period.Key,
                PeriodStart = period.Start,
                PeriodEnd = period.End,
                CurrentPeriodDays = currentPeriodDays,
                CurrentPeriodAmount = currentPeriodDays * dailyRate,
                UnpaidDays = unpaidDays,
                DailyRate = dailyRate,
                UnpaidAmount = unpaidAmount,
                LastPaymentDate = lastDate,
                PaymentRequestStatus = (string)sub.PaymentRequestStatus,
                PaymentRequestedAmount = (decimal)sub.PaymentRequestedAmount,
                PaymentRequestedAt = sub.PaymentRequestedAt
            };
        }

        // 📌 WHAT THIS FUNCTION DOES: Visitor confirms receipt of payment
        //    Accurately clears only covered days for partial payments and prevents dues wipe!
        // Provider ki payment confirmation save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> ProviderConfirmPayment(int subscriptionId, string action)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var subscriptions = _context.Subscriptions.Where(s => s.SubscriptionId == subscriptionId);
            if (action.ToUpperInvariant() is not ("CONFIRM" or "APPROVE" or "ACCEPT"))
            {
                int changed = await subscriptions.ExecuteUpdateAsync(u => u.SetProperty(s => s.PaymentRequestStatus, "REQUESTED"));
                await transaction.CommitAsync();
                return changed;
            }

            // Lock this subscription until the payment and its coverage have both been saved.
            await subscriptions.ExecuteUpdateAsync(u => u.SetProperty(s => s.PaymentRequestStatus, s => s.PaymentRequestStatus));
            var subscription = await subscriptions.FirstOrDefaultAsync();
            if (subscription == null)
            {
                return 0;
            }

            decimal amount = subscription.PaymentRequestedAmount ?? 0m;
            decimal rate = subscription.DailyRate;
            DateTime? paymentRequestedAt = subscription.PaymentRequestedAt;
            var billingPeriod = GetBillingWindow(
                subscription.BillingCycle,
                subscription.StartDate,
                paymentRequestedAt?.Date ?? _context.Clock.Today).Key;
            DateTime? lastDate = subscription.LastPaymentDate;
            var unpaid = await GetUnpaidSummaryPayment(subscriptionId);
            decimal totalUnpaidAmount = unpaid?.UnpaidAmount ?? 0m;
            int totalUnpaidDays = unpaid?.UnpaidDays ?? 0;

            if (amount <= 0m && totalUnpaidAmount > 0m)
            {
                amount = totalUnpaidAmount;
                rate = unpaid?.DailyRate ?? rate;
            }
            if (amount <= 0m)
            {
                return 0;
            }

            decimal totalPaidEver = await TotalPaid(subscriptionId, subscription.StartDate);
            var attendance = BillableAttendance(subscriptionId);
            int settledDays = await attendance.CountAsync(a => lastDate != null && a.AttendanceDate <= lastDate);
            decimal priorCredit = Math.Max(0m, totalPaidEver - settledDays * rate);
            int coveredDays = rate > 0m ? (int)((amount + priorCredit) / rate) : 1;
            DateTime? newLastPaymentDate = lastDate;

            if (amount >= totalUnpaidAmount && totalUnpaidAmount > 0m)
            {
                newLastPaymentDate = _context.Clock.Today;
                coveredDays = Math.Max(coveredDays, totalUnpaidDays);
            }
            else if (coveredDays >= totalUnpaidDays && totalUnpaidDays > 0)
            {
                newLastPaymentDate = _context.Clock.Today;
            }
            else if (coveredDays > 0)
            {
                newLastPaymentDate = await attendance
                    .Where(a => lastDate == null || a.AttendanceDate > lastDate)
                    .OrderBy(a => a.AttendanceDate)
                    .Skip(coveredDays - 1)
                    .Select(a => (DateTime?)a.AttendanceDate)
                    .FirstOrDefaultAsync() ?? lastDate;
            }

            await subscriptions.ExecuteUpdateAsync(u => u
                .SetProperty(s => s.LastPaymentDate, newLastPaymentDate)
                .SetProperty(s => s.PaymentRequestStatus, "NONE")
                .SetProperty(s => s.PaymentRequestedAmount, 0m));

            var payments = _context.Payments.Where(p => p.SubscriptionId == subscriptionId && p.BillingMonth == billingPeriod);
            int updated = await payments.ExecuteUpdateAsync(u => u
                .SetProperty(p => p.TotalAmount, p => p.TotalAmount + amount)
                .SetProperty(p => p.PresentDays, p => p.PresentDays + coveredDays)
                .SetProperty(p => p.DailyRate, rate)
                .SetProperty(p => p.Status, "PAID")
                .SetProperty(p => p.PaymentMethod, "CASH")
                .SetProperty(p => p.PaymentDate, _context.Clock.Today)
                .SetProperty(p => p.ConfirmedByProvider, true));
            if (updated == 0)
            {
                _context.Payments.Add(new Payment
                {
                    SubscriptionId = subscriptionId, BillingMonth = billingPeriod, PresentDays = coveredDays,
                    DailyRate = rate, TotalAmount = amount, Status = "PAID", PaymentMethod = "CASH",
                    PaymentDate = _context.Clock.Today, ConfirmedByProvider = true
                });
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return updated > 0 ? 2 : 1;
        }

        // 📌 WHAT THIS FUNCTION DOES: Calculates monthly payment breakdown from MySQL:
        //    Present/Absent/Pending counts, Product Totals, Date-wise Details, and Total Payment.
        // Month ki deliveries aur bill ki details banata hai.
        // Endpoint: Backend helper.
        private async Task<object?> GetMonthlyBreakdownPayment(int subscriptionId, int year, int month)
        {
            var sub = (dynamic?)await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => new { subscription_id = row.SubscriptionId, daily_rate = row.DailyRate, product_details = row.ProductDetails, provider_id = row.ProviderId })
                .FirstOrDefaultAsync();
            if (sub == null)
            {
                return null;
            }

            decimal dailyRate = (decimal)(sub.daily_rate ?? 0m);
            string productDetails = (string)(sub.product_details ?? "");
            string monthPrefix = $"{year:D4}-{month:D2}";

            var attRows = await _context.AttendanceRecords
                .Where(a => a.SubscriptionId == subscriptionId && a.AttendanceDate.Year == year && a.AttendanceDate.Month == month)
                .OrderBy(a => a.AttendanceDate)
                .Select(a => new { attendance_date = a.AttendanceDate, status = a.Status, visit_status = a.VisitStatus, quantity = a.Quantity, notes = a.Notes })
                .ToListAsync();

            int presentDays = attRows.Count(r => ((string)(r.status ?? "")).ToUpperInvariant() == "PRESENT");
            int absentDays = attRows.Count(r => ((string)(r.status ?? "")).ToUpperInvariant() == "ABSENT");
            int pendingDays = attRows.Count(r => ((string)(r.status ?? "")).ToUpperInvariant() == "PENDING");

            var parsedProducts = productDetails
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToList();

            decimal sharePerProduct = parsedProducts.Count > 0 ? Math.Round(dailyRate / parsedProducts.Count, 2) : dailyRate;
            var productTotals = parsedProducts.Select(p => new
            {
                ProductName = p,
                DaysCount = presentDays,
                UnitRate = sharePerProduct,
                TotalAmount = Math.Round(sharePerProduct * presentDays, 2)
            }).ToList();

            var dateWiseDetails = attRows
                .Where(r => ((string)(r.status ?? "")).ToUpperInvariant() == "PRESENT")
                .Select(r =>
                {
                    DateTime dt = Convert.ToDateTime(r.attendance_date);
                    decimal qty = r.quantity != null ? Convert.ToDecimal(r.quantity) : 1m;
                    decimal dayTotal = dailyRate;
                    return new
                    {
                        Date = dt.ToString("yyyy-MM-dd"),
                        DisplayDate = dt.ToString("ddd, d MMM"),
                        Status = "Present",
                        ProductDetails = string.IsNullOrWhiteSpace(productDetails) ? "Daily Service" : productDetails,
                        Quantity = qty,
                        DayTotal = dayTotal
                    };
                }).ToList();

            decimal totalPayment = Math.Round(presentDays * dailyRate, 2);

            return new
            {
                SubscriptionId = subscriptionId,
                BillingMonth = monthPrefix,
                PresentDays = presentDays,
                AbsentDays = absentDays,
                PendingDays = pendingDays,
                DailyRate = dailyRate,
                ProductCount = Math.Max(parsedProducts.Count, 1),
                ProductTotals = productTotals,
                DateWiseDetails = dateWiseDetails,
                TotalPayment = totalPayment
            };
        }
        // Un attendance entries ko chunta hai jin ka bill banta hai.
        // Endpoint: Backend helper.
        private IQueryable<Attendance> BillableAttendance(int subscriptionId)
        {
            return _context.AttendanceRecords.Where(a => a.SubscriptionId == subscriptionId
                && a.Status == "PRESENT" && (a.IsSkipped == null || a.IsSkipped == false));
        }

        // Subscription ki paid payments ka total nikalta hai.
        // Endpoint: Backend helper.
        private async Task<decimal> TotalPaid(int subscriptionId, DateTime? startDate)
        {
            return await _context.Payments
                .Where(p => p.SubscriptionId == subscriptionId && p.Status == "PAID"
                    && (startDate == null || p.PaymentDate == null || p.PaymentDate >= startDate))
                .SumAsync(p => (decimal?)p.TotalAmount) ?? 0m;
        }

        private static (string Key, DateTime Start, DateTime End) GetBillingWindow(string billingCycle, DateTime planStart, DateTime targetDate)
        {
            DateTime start;
            DateTime end;
            string cycle = (billingCycle ?? "MONTHLY").Trim().ToUpperInvariant();

            if (cycle == "WEEKLY")
            {
                DateTime anchor = planStart.Date;
                int weeksFromStart = targetDate.Date < anchor ? 0 : (targetDate.Date - anchor).Days / 7;
                start = anchor.AddDays(weeksFromStart * 7);
                end = start.AddDays(6);
                return ($"W{start:yyyy-MM-dd}", start, end);
            }

            if (cycle == "DAILY")
            {
                start = targetDate.Date;
                return ($"D{start:yyyy-MM-dd}", start, start);
            }

            start = new DateTime(targetDate.Year, targetDate.Month, 1);
            end = start.AddMonths(1).AddDays(-1);
            return (start.ToString("yyyy-MM", CultureInfo.InvariantCulture), start, end);
        }
    }
}
