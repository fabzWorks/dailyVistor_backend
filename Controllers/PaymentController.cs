using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /payments  -  mahine ka hisaab (present din x rate) aur payment confirm
    [ApiController]
    [Route("api/my/payment")]
    [Route("api/payment")]
    [Route("api/my/payments")]
    [Route("api/payments")]
    public class PaymentController : ControllerBase
    {
        private readonly AppDbContext db;

        public PaymentController(AppDbContext context)
        {
            db = context;
        }

        // GET /payments/subscription/5?billingMonth=2026-11
        // Payment pehle se save ho to wohi, warna attendance se abhi hisaab laga kar.
        [HttpGet("subscription/{subscriptionId}")]
        public IActionResult GetMonthlyPayment(int subscriptionId, string? billingMonth = null)
        {
            if (string.IsNullOrWhiteSpace(billingMonth))
            {
                billingMonth = DateTime.Now.ToString("yyyy-MM");
            }

            try
            {
                // 1. Is mahine ki payment pehle se save hai?
                var existing = db.Payments
                    .Where(p => p.SubscriptionId == subscriptionId && p.BillingMonth == billingMonth)
                    .Select(p => new
                    {
                        p.PaymentId,
                        p.SubscriptionId,
                        p.BillingMonth,
                        p.PresentDays,
                        p.DailyRate,
                        p.TotalAmount,
                        p.Status,
                        p.PaymentMethod,
                        p.PaymentDate,
                        p.ConfirmedByProvider,
                        p.CreatedAt
                    })
                    .FirstOrDefault();

                if (existing != null)
                {
                    return Ok(existing);
                }

                // 2. Nahi to subscription dhoondo (sirf wahi columns jo hisaab mein chahiye)
                var sub = db.Subscriptions
                    .Where(s => s.SubscriptionId == subscriptionId)
                    .Select(s => new
                    {
                        s.ProviderId,
                        s.DailyRate,
                        s.Schedule,
                        s.VisitTime,
                        s.VisitEndTime,
                        s.GroupsJson
                    })
                    .FirstOrDefault();

                if (sub == null)
                {
                    return NotFound(new { message = "Subscription not found" });
                }

                decimal fallbackRate = sub.DailyRate;
                var groups = ScheduleLogic.GroupsOfSubscription(sub.Schedule, sub.VisitTime, sub.VisitEndTime, sub.GroupsJson);
                var prices = Helpers.PriceMap(db, sub.ProviderId);

                // 3. Is mahine ke PRESENT din ("2026-11" -> saal 2026, mahina 11)
                var presentDates = new List<DateTime>();
                if (DateTime.TryParseExact(billingMonth + "-01", "yyyy-MM-dd",
                        System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime monthStart))
                {
                    presentDates = db.Attendances
                        .Where(a => a.SubscriptionId == subscriptionId
                                    && a.Status == "PRESENT"
                                    && a.AttendanceDate.Year == monthStart.Year
                                    && a.AttendanceDate.Month == monthStart.Month)
                        .Select(a => a.AttendanceDate)
                        .ToList();
                }

                // 4. Har present din ka rate: us din ke products ki quantity x price
                int presentDays = presentDates.Count;
                decimal totalAmount = 0;

                foreach (var date in presentDates)
                {
                    string day = date.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);   // Mon, Tue ...
                    decimal rate = 0;

                    foreach (var g in groups.Where(x => x.Days.Any(d => string.Equals(d, day, StringComparison.OrdinalIgnoreCase))))
                    {
                        foreach (var item in g.Items)
                        {
                            if (prices.TryGetValue(ScheduleLogic.NormalizeProduct(item.ProductName), out decimal unit))
                            {
                                rate += item.Quantity * unit;
                            }
                        }
                    }

                    if (rate <= 0)
                    {
                        rate = fallbackRate;   // price na mile to subscription ka rate
                    }

                    totalAmount += rate;
                }

                totalAmount = Math.Round(totalAmount, 2);
                decimal dailyRate = presentDays > 0 ? Math.Round(totalAmount / presentDays, 2) : fallbackRate;

                return Ok(new
                {
                    SubscriptionId = subscriptionId,
                    BillingMonth = billingMonth,
                    PresentDays = presentDays,
                    DailyRate = dailyRate,
                    TotalAmount = totalAmount,
                    Status = "PENDING",
                    PaymentMethod = "CASH",
                    ConfirmedByProvider = false
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /payments/confirm?subscriptionId=5&billingMonth=2026-11&amount=3000&presentDays=30&dailyRate=100&method=CASH
        // Us mahine ki payment pehle se ho to usay PAID kar do, warna nayi bana do.
        [HttpPost("confirm")]
        public IActionResult ConfirmPayment(
            int subscriptionId,
            string billingMonth,
            decimal amount,
            int presentDays,
            decimal dailyRate,
            string method = "CASH")
        {
            try
            {
                var payment = db.Payments
                    .Where(p => p.SubscriptionId == subscriptionId && p.BillingMonth == billingMonth)
                    .FirstOrDefault();

                if (payment == null)
                {
                    payment = new PaymentEntity
                    {
                        SubscriptionId = subscriptionId,
                        BillingMonth = billingMonth,
                        PresentDays = presentDays,
                        DailyRate = dailyRate,
                        TotalAmount = amount
                    };
                    db.Payments.Add(payment);
                }

                payment.Status = "PAID";
                payment.PaymentMethod = method;
                payment.PaymentDate = DateTime.Today;
                payment.ConfirmedByProvider = true;

                db.SaveChanges();

                return Ok(new { message = "Payment confirmed successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // GET /api/my/payments/resident/1   -> resident ki saari payments (naya mahina pehle)
[HttpGet("resident/{residentId}")]
public IActionResult GetByResident(int residentId)
{
    try
    {
        var list = db.Payments
            .Where(p => db.Subscriptions.Any(s => s.SubscriptionId == p.SubscriptionId && s.ResidentId == residentId))
            .OrderByDescending(p => p.BillingMonth)
            .Select(p => new
            {
                p.PaymentId,
                p.SubscriptionId,
                p.BillingMonth,
                p.PresentDays,
                p.DailyRate,
                p.TotalAmount,
                p.Status,
                p.PaymentMethod,
                p.PaymentDate,
                p.ConfirmedByProvider,
                p.CreatedAt,

                ServiceName = db.Services
                    .Where(x => x.ServiceId == db.Subscriptions
                        .Where(s => s.SubscriptionId == p.SubscriptionId)
                        .Select(s => s.ServiceId)
                        .FirstOrDefault())
                    .Select(x => x.ServiceName)
                    .FirstOrDefault()
            })
            .ToList();

        return Ok(list);
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}

// GET /api/my/payments/provider/1   -> provider ke clients ki saari payments
[HttpGet("provider/{providerId}")]
public IActionResult GetByProvider(int providerId)
{
    try
    {
        var list = db.Payments
            .Where(p => db.Subscriptions.Any(s => s.SubscriptionId == p.SubscriptionId && s.ProviderId == providerId))
            .OrderByDescending(p => p.BillingMonth)
            .Select(p => new
            {
                p.PaymentId,
                p.SubscriptionId,
                p.BillingMonth,
                p.PresentDays,
                p.DailyRate,
                p.TotalAmount,
                p.Status,
                p.PaymentMethod,
                p.PaymentDate,
                p.ConfirmedByProvider,
                p.CreatedAt,

                ResidentName = db.Users
                    .Where(u => u.UserId == db.Subscriptions
                        .Where(s => s.SubscriptionId == p.SubscriptionId)
                        .Select(s => s.ResidentId)
                        .FirstOrDefault())
                    .Select(u => u.UserName)
                    .FirstOrDefault()
            })
            .ToList();

        return Ok(list);
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}
    }
}

