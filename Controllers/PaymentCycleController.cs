using System.Data;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/payments")]
    public class PaymentCycleController(AppDbContext db, BillingSessions sessions) : ControllerBase
    {
        [HttpGet("cycles/subscription/{subscriptionId:int}")]
        public IActionResult List(int subscriptionId)
        {
            if (sessions.Read(Request) is not int userId) return SignInRequired();
            var sub = db.Subscriptions.Find(subscriptionId);
            if (sub == null) return NotFound(new { message = "Subscription not found." });
            if (sub.ResidentId != userId && ProviderUserId(sub.ProviderId) != userId)
                return StatusCode(403, new { message = "This subscription belongs to a different account." });

            var cycles = db.PaymentCycles.Where(c => c.SubscriptionId == subscriptionId && c.TotalAmount > 0)
                .OrderByDescending(c => c.PeriodStart).ToList()
                .Select(c => new
                {
                    c.PaymentCycleId, c.PeriodStart,
                    LastServiceDate = c.PeriodEnd.AddDays(-1),
                    DueDate = c.IsFinal ? c.PeriodEnd.AddDays(-1) : c.PeriodEnd,
                    c.PresentDays, c.TotalAmount, c.Status, c.IsFinal, c.PaidAt
                });
            return Ok(new { subscriptionStatus = sub.Status, sub.CancellationRequestedAt, cycles });
        }

        [HttpPost("subscription/{subscriptionId:int}/cancel")]
        public IActionResult Cancel(int subscriptionId)
        {
            if (sessions.Read(Request) is not int userId) return SignInRequired();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.ReadCommitted);
            var sub = BillingCycles.LockSubscription(db, subscriptionId);
            if (sub == null) return NotFound(new { message = "Subscription not found." });
            if (sub.ResidentId != userId)
                return StatusCode(403, new { message = "Only the resident can request cancellation." });

            if (sub.Status == "COMPLETED") return Ok(new { status = "CANCELLED" });
            if (sub.CancellationRequestedAt != null) return Ok(new { status = "PAYMENT_REQUIRED" });

            var now = DateTime.Now;
            if (db.Attendances.Any(a => a.SubscriptionId == subscriptionId && a.AttendanceDate == now.Date &&
                !a.IsSkipped && (a.VisitStatus == "ON_THE_WAY" || a.VisitStatus == "ARRIVED")))
            {
                return Conflict(new { message = "Finish or decline today's delivery before requesting cancellation." });
            }

            sub.CancellationRequestedAt = now;
            sub.Status = "PAUSED";
            BillingCycles.Generate(db, sub, now.Date);
            bool cancelled = BillingCycles.FinishCancellation(db, sub);
            db.SaveChanges();
            transaction.Commit();
            return Ok(new { status = cancelled ? "CANCELLED" : "PAYMENT_REQUIRED" });
        }

        [HttpPost("cycles/{paymentId:int}/submit")]
        public IActionResult Submit(int paymentId) => UpdatePayment(paymentId, approve: false);

        [HttpPost("cycles/{paymentId:int}/approve")]
        public IActionResult Approve(int paymentId) => UpdatePayment(paymentId, approve: true);

        private IActionResult UpdatePayment(int paymentId, bool approve)
        {
            if (sessions.Read(Request) is not int userId) return SignInRequired();
            int subscriptionId = db.PaymentCycles.Where(c => c.PaymentCycleId == paymentId)
                .Select(c => c.SubscriptionId).FirstOrDefault();
            if (subscriptionId == 0) return NotFound(new { message = "Payment not found." });

            using var transaction = db.Database.BeginTransaction(IsolationLevel.ReadCommitted);
            var sub = BillingCycles.LockSubscription(db, subscriptionId);
            if (sub == null) return NotFound(new { message = "Subscription not found." });
            int providerUserId = ProviderUserId(sub.ProviderId);
            if (userId != (approve ? providerUserId : sub.ResidentId))
                return StatusCode(403, new { message = "This payment action belongs to a different account." });

            var cycle = db.PaymentCycles.Single(c => c.PaymentCycleId == paymentId);
            if (cycle.Status == "PAID" || (!approve && cycle.Status == "PENDING"))
                return Ok(new { cycle.Status, cancelled = sub.Status == "COMPLETED" });
            if (approve && cycle.Status != "PENDING")
                return Conflict(new { message = "The resident has not reported this payment yet." });

            if (approve)
            {
                cycle.Status = "PAID";
                cycle.PaidAt = DateTime.Now;
                BillingCycles.AddNotice(db, sub.ResidentId, cycle, "PAYMENT_CONFIRMED", "Payment cleared",
                    $"The visitor confirmed your payment of Rs. {cycle.TotalAmount:N2}.");
            }
            else
            {
                cycle.Status = "PENDING";
                var resident = db.Users.Where(u => u.UserId == sub.ResidentId).Select(u => u.UserName).First();
                BillingCycles.AddNotice(db, providerUserId, cycle, "PAYMENT_REVIEW", "Payment awaiting approval",
                    $"{resident} reported paying Rs. {cycle.TotalAmount:N2} for {cycle.PresentDays} service day(s). Confirm when you receive it.");
            }

            db.SaveChanges();
            if (approve && BillingCycles.FinishCancellation(db, sub)) db.SaveChanges();
            transaction.Commit();
            return Ok(new { cycle.Status, cancelled = sub.Status == "COMPLETED" });
        }

        private int ProviderUserId(int providerId) => db.ServiceProviders
            .Where(p => p.ProviderId == providerId).Select(p => p.UserId).FirstOrDefault();

        private IActionResult SignInRequired() =>
            Unauthorized(new { message = "Sign in again with your account password to manage payments." });
    }
}
