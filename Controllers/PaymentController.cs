using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 💳 PAYMENT CONTROLLER (/api/payments)
    // Formula: Total Payment = Present Days × Daily Rate
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/payments")]
    public class PaymentController : ControllerBase
    {
        private readonly PaymentRepository _payRepo;

        public PaymentController(PaymentRepository payRepo)
        {
            _payRepo = payRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns payment card info (Present Days, Daily Rate, Total).
        // 🔗 ROUTE: GET /api/payments/subscription/1?billingMonth=2026-02
        // 📥 INPUTS: subscriptionId, billingMonth (optional).
        // 📤 RETURNS: Object with PresentDays (e.g. 20), DailyRate (Rs. 200), Total (Rs. 4,000).
        // ========================================================================
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetMonthlyPayment(int subscriptionId, string? billingMonth = null)
        {
            if (string.IsNullOrWhiteSpace(billingMonth))
            {
                billingMonth = DateTime.Now.ToString("yyyy-MM");
            }

            var payment = await _payRepo.GetOrCalculateMonthlyPayment(subscriptionId, billingMonth);
            if (payment == null) return NotFound(new { message = "Subscription not found" });
            return Ok(payment);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Marks a month as PAID (Cash or Online).
        // 🔗 ROUTE: POST /api/payments/confirm
        // 📥 INPUTS: subscriptionId, billingMonth, amount, presentDays, dailyRate, method.
        // 💾 SAVES: Records row in Payment table with status = 'PAID'.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment(
            int subscriptionId, 
            string billingMonth, 
            decimal amount, 
            int presentDays, 
            decimal dailyRate, 
            string method = "CASH")
        {
            await _payRepo.ConfirmPayment(subscriptionId, billingMonth, amount, presentDays, dailyRate, method);
            return Ok(new { message = "Payment confirmed successfully!" });
        }
    }
}
