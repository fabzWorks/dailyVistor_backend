using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📋 SUBSCRIPTION CONTROLLER (/api/subscriptions)
    // Endpoints for active contracts between residents and providers
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/subscriptions")]
    public class SubscriptionController : ControllerBase
    {
        private readonly SubscriptionRepository _subRepo;

        public SubscriptionController(SubscriptionRepository subRepo)
        {
            _subRepo = subRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Fetches details of 1 subscription by its ID.
        // 🔗 ROUTE: GET /api/subscriptions/1
        // 📥 INPUTS: id (subscription ID).
        // 📤 RETURNS: Full subscription information.
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var sub = await _subRepo.GetById(id);
            if (sub == null) return NotFound(new { message = "Subscription not found" });
            return Ok(sub);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Gets all subscriptions belonging to a resident.
        // 🔗 ROUTE: GET /api/subscriptions/resident/1
        // 📥 INPUTS: residentId.
        // 📤 RETURNS: Array of resident subscriptions.
        // ========================================================================
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
            var subs = await _subRepo.GetByResident(residentId);
            return Ok(subs);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Gets all clients/subscriptions assigned to a provider.
        // 🔗 ROUTE: GET /api/subscriptions/provider/1
        // 📥 INPUTS: providerId.
        // 📤 RETURNS: Array of provider client subscriptions.
        // ========================================================================
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
            var subs = await _subRepo.GetByProvider(providerId);
            return Ok(subs);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Creates a new active subscription (called when provider accepts a request).
        // 🔗 ROUTE: POST /api/subscriptions
        // 📥 INPUTS: residentId, providerId, serviceId, productDetails, schedule, visitTime, visitEndTime, dailyRate, requestId.
        // 💾 SAVES: Creates a new row in Subscription table and marks ServiceRequest as 'ACCEPTED'.
        // 📤 RETURNS: The new subscriptionId.
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] JsonElement body)
        {
            int residentId = 1;
            if (body.TryGetProperty("residentId", out var rProp))
            {
                if (rProp.ValueKind == JsonValueKind.Number) residentId = rProp.GetInt32();
                else if (int.TryParse(rProp.GetString(), out var rParsed)) residentId = rParsed;
            }

            int providerId = 1;
            if (body.TryGetProperty("providerId", out var pProp))
            {
                if (pProp.ValueKind == JsonValueKind.Number) providerId = pProp.GetInt32();
                else if (int.TryParse(pProp.GetString(), out var pParsed)) providerId = pParsed;
            }

            int serviceId = 1;
            if (body.TryGetProperty("serviceId", out var sProp))
            {
                if (sProp.ValueKind == JsonValueKind.Number) serviceId = sProp.GetInt32();
                else if (int.TryParse(sProp.GetString(), out var sParsed)) serviceId = sParsed;
            }

            string productDetails = body.TryGetProperty("productDetails", out var pdProp) ? (pdProp.GetString() ?? "Daily Service") : "Daily Service";
            string schedule = body.TryGetProperty("schedule", out var schProp) ? (schProp.GetString() ?? "Daily") : "Daily";
            string visitTime = body.TryGetProperty("visitTime", out var vtProp) ? (vtProp.GetString() ?? "07:00 AM") : "07:00 AM";
            string visitEndTime = body.TryGetProperty("visitEndTime", out var vetProp) ? (vetProp.GetString() ?? "08:00 AM") : "08:00 AM";

            decimal dailyRate = 200.00m;
            if (body.TryGetProperty("dailyRate", out var drProp))
            {
                if (drProp.ValueKind == JsonValueKind.Number) dailyRate = drProp.GetDecimal();
                else if (decimal.TryParse(drProp.GetString(), out var drParsed)) dailyRate = drParsed;
            }

            int? requestId = null;
            if (body.TryGetProperty("requestId", out var reqProp) && reqProp.ValueKind != JsonValueKind.Null)
            {
                if (reqProp.ValueKind == JsonValueKind.Number) requestId = reqProp.GetInt32();
                else if (int.TryParse(reqProp.GetString(), out var reqParsed)) requestId = reqParsed;
            }

            int subId = await _subRepo.Create(
                requestId, residentId, providerId, serviceId,
                productDetails, schedule, visitTime, visitEndTime, dailyRate
            );
            return Ok(new { message = "Subscription activated successfully!", subscriptionId = subId });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Pauses or completes a subscription.
        // 🔗 ROUTE: PUT /api/subscriptions/1/status?status=PAUSED
        // 📥 INPUTS: id, status ('ACTIVE', 'PAUSED', 'COMPLETED').
        // 💾 SAVES: Updates status column in Subscription table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
            await _subRepo.UpdateStatus(id, status);
            return Ok(new { message = $"Subscription status updated to {status}" });
        }
    }
}
