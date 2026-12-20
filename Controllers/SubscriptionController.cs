// Resident aur provider ki active services aur subscription changes ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: SubscriptionController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // 📋 SUBSCRIPTION CONTROLLER (/api/subscriptions)
    // Manages active delivery agreements between residents and providers.
    // Every endpoint follows 3 simple steps:
    //   1. 📥 INPUT: Read parameters from the URL or JSON body
    //   2. 💾 DATABASE: Call the repository to query or save
    //   3. 📤 OUTPUT: Return clean JSON to the mobile app
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/subscriptions")]
    public partial class SubscriptionController : ControllerBase
    {
        private readonly PaymentController _payController;
        private readonly NotificationController _notifController;

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER
        private readonly AppDbContext _context;

        public SubscriptionController(AppDbContext context, AttendanceController attController, PaymentController payController, NotificationController notifController)
        {
            _context = context;
            _attController = attController;
            _payController = payController;
            _notifController = notifController;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER

        // 📌 ENDPOINT 1: Get single subscription details
        // 🔗 ROUTE: GET /api/subscriptions/{id}
        // 📥 INPUT: id (subscription ID)
        // 💾 DATABASE: SELECT from Subscription JOIN User, Service
        // 📤 OUTPUT: Subscription object or 404 NotFound
        // 📱 USED IN SCREEN: Resident Record (ResidentRecordDetailView) & Provider Record (ResidentSubscriptionDetailView)
        // SEARCH ID: SUBSCRIPTION_LIST
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var sub = await ReadSubscription(id);
            if (sub == null)
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(sub);
        }
        // SEARCH ID: SUBSCRIPTION_LIST

        // 📌 ENDPOINT 2: Get all subscriptions for a resident
        // 🔗 ROUTE: GET /api/subscriptions/resident/{residentId}
        // 📥 INPUT: residentId (e.g. 1)
        // 💾 DATABASE: SELECT resident's own subscriptions + delegated neighbor services
        // 📤 OUTPUT: List of active subscription cards
        // 📱 USED IN SCREEN: Resident Home, Activity, Schedule & Profile Screens (ResidentHomeView, ResidentStatusView, ResidentScheduleView, ResidentProfileView)
        // SEARCH ID: SUBSCRIPTION_LIST
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
            var subs = await GetByResidentSubscription(residentId);
            return Ok(subs);
        }
        // SEARCH ID: SUBSCRIPTION_LIST

        // 📌 ENDPOINT 3: Get all clients assigned to a provider
        // 🔗 ROUTE: GET /api/subscriptions/provider/{providerId}
        // 📥 INPUT: providerId (e.g. 1)
        // 💾 DATABASE: SELECT all active clients for this provider
        // 📤 OUTPUT: List of client delivery cards
        // 📱 USED IN SCREEN: Visitor Home, Activity, Schedule & Profile Screens (VisitorHomeView, VisitorActivityView, VisitorScheduleView, VisitorProfileView)
        // SEARCH ID: SUBSCRIPTION_LIST
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
            var subs = await GetByProviderSubscription(providerId);
            return Ok(subs);
        }
        // SEARCH ID: SUBSCRIPTION_LIST

        // 📌 ENDPOINT 4: Create a new subscription
        // 🔗 ROUTE: POST /api/subscriptions
        // 📥 INPUT: JSON body with residentId, providerId, serviceId, schedule, dailyRate
        // 💾 DATABASE: INSERT into Subscription table, set ServiceRequest to 'ACCEPTED'
        // 📤 OUTPUT: 200 OK with new subscriptionId
        // 📱 USED IN SCREEN: New Subscription Direct Creation (RequestServiceView)
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_CREATE
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] JsonElement body)
        {
            // 1. Read input values safely
            int residentId = ReadInt(body, "residentId", 1);
            int providerId = ReadInt(body, "providerId", 1);
            int serviceId = ReadInt(body, "serviceId", 1);
            string productDetails = ReadString(body, "productDetails", "Daily Service");
            string schedule = ReadString(body, "schedule", "Daily");
            string visitTime = ReadString(body, "visitTime", "07:00 AM");
            string visitEndTime = ReadString(body, "visitEndTime", "08:00 AM");
            decimal dailyRate = ReadDecimal(body, "dailyRate", 200.00m);
            int? requestId = ReadNullableInt(body, "requestId");

            // 2. Save new subscription to database
            int subId = await InsertSubscription(
                requestId, residentId, providerId, serviceId,
                productDetails, schedule, visitTime, visitEndTime, dailyRate
            );

            // 3. Return response
            return Ok(new { message = "Subscription activated successfully!", subscriptionId = subId });
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_CREATE

        // 📌 ENDPOINT 5: Update subscription status (ACTIVE, PAUSED)
        // 🔗 ROUTE: PUT /api/subscriptions/{id}/status?status=PAUSED
        // 📥 INPUT: id, status string
        // 💾 DATABASE: UPDATE Subscription SET status = @status
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Pause / Resume Subscription Status
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_UPDATE_STATUS
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
            // If cancelling via status endpoint, verify unpaid dues first
            if (status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase))
            {
                var unpaid = await _payController.GetUnpaidSummaryPayment(id);
                if (unpaid != null && unpaid.UnpaidAmount > 0)
                {
                    return BadRequest(new
                    {
                        message = $"Cannot cancel subscription. Outstanding balance of Rs. {unpaid.UnpaidAmount} must be cleared first.",
                        unpaidAmount = unpaid.UnpaidAmount,
                        unpaidDays = unpaid.UnpaidDays
                    });
                }
            }

            await UpdateStatusSubscription(id, status);
            return Ok(new { message = $"Subscription status updated to {status}" });
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_UPDATE_STATUS

        // 📌 ENDPOINT 6: Cancel subscription (verifies zero unpaid balance first)
        // 🔗 ROUTE: POST /api/subscriptions/{id}/cancel
        // 📥 INPUT: id (subscription ID)
        // 💾 DATABASE: 1. Checks unpaid dues. 2. Sets status = 'CANCELLED'. 3. Sends alerts.
        // 📤 OUTPUT: Success confirmation or BadRequest if unpaid dues remain
        // 📱 USED IN SCREEN: Resident Record & Provider Record -> Cancel Subscription Button
        // SEARCH ID: SUBSCRIPTION_CANCEL
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            // Step 1: Check if there is any pending unpaid bill
            var unpaid = await _payController.GetUnpaidSummaryPayment(id);
            if (unpaid != null && unpaid.UnpaidAmount > 0)
            {
                return BadRequest(new
                {
                    message = $"Cannot cancel subscription. Outstanding balance of Rs. {unpaid.UnpaidAmount} must be cleared first.",
                    unpaidAmount = unpaid.UnpaidAmount,
                    unpaidDays = unpaid.UnpaidDays
                });
            }

            // Step 2: Fetch subscription info so we know who to notify
            var sub = await ReadSubscription(id);
            if (sub == null)
            {
                return NotFound(new { message = "Subscription not found." });
            }

            // Step 3: Mark subscription as CANCELLED in database
            int rows = await CancelSubscription(id);
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found." });
            }

            // Step 4: Send notification to resident
            int residentId = (int)sub.ResidentId;
            string serviceName = (string)sub.ServiceName;
            await _notifController.InsertNotification(residentId, "Subscription Cancelled", $"Your subscription for {serviceName} has been cancelled. All dues were settled.", "VISIT");

            // Step 5: Send notification to provider
            if (sub.ProviderUserId != null)
            {
                int providerUserId = (int)sub.ProviderUserId;
                if (providerUserId > 0)
                {
                    await _notifController.InsertNotification(providerUserId, "Subscription Cancelled", $"The subscription for {serviceName} with resident {sub.ResidentName} has been cancelled.", "VISIT");
                }
            }

            return Ok(new { message = "Subscription cancelled successfully. All cards will be removed." });
        }
        // SEARCH ID: SUBSCRIPTION_CANCEL

        // 📌 ENDPOINT 7: Update ongoing plan details (quantity, price, schedule)
        // 🔗 ROUTE: PUT /api/subscriptions/{id}/plan
        // 📥 INPUT: id, dailyRate, productDetails, optional schedule and visit times
        // 💾 DATABASE: UPDATE Subscription SET daily_rate = ..., product_details = ...
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Provider Record -> Update Products & Daily Rate
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        [HttpPut("{id}/plan")]
        public async Task<IActionResult> UpdatePlan(int id, [FromBody] JsonElement body)
        {
            decimal dailyRate = ReadDecimal(body, "dailyRate", 0m);
            string productDetails = ReadString(body, "productDetails", "");
            string? schedule = ReadNullableString(body, "schedule");
            string? visitTime = ReadNullableString(body, "visitTime");
            string? visitEndTime = ReadNullableString(body, "visitEndTime");

            await UpdatePlanSubscription(id, dailyRate, productDetails, schedule, visitTime, visitEndTime);
            return Ok(new { message = "Subscription plan updated successfully" });
        }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // 📌 ENDPOINT 8: Resident submits a plan modification request to provider
        // 🔗 ROUTE: POST /api/subscriptions/{id}/plan/request
        // 📥 INPUT: id, dailyRate, productDetails
        // 💾 DATABASE: Sets pending_daily_rate and plan_change_status = 'REQUESTED'
        // 📤 OUTPUT: Confirmation message
        // 📱 USED IN SCREEN: Provider Record -> Request Ongoing Plan Change (ResidentSubscriptionDetailView+PlanChange)
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        [HttpPost("{id}/plan/request")]
        public async Task<IActionResult> RequestPlanChange(int id, [FromBody] JsonElement body)
        {
            decimal dailyRate = ReadDecimal(body, "dailyRate", 0m);
            string productDetails = ReadString(body, "productDetails", "");

            int rows = await RequestPlanChangeSubscription(id, dailyRate, productDetails);
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found." });
            }

            return Ok(new { message = "Plan change request submitted to provider for confirmation." });
        }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // 📌 ENDPOINT 9: Provider or Resident responds to plan change request
        // 🔗 ROUTE: POST /api/subscriptions/{id}/plan/respond
        // 📥 INPUT: id, action ("APPROVE", "COUNTER", "DECLINE"), optional counter details
        // 💾 DATABASE: Updates or accepts pending plan changes
        // 📤 OUTPUT: Confirmation message
        // 📱 USED IN SCREEN: Resident Record -> Accept / Counter / Decline Plan Change (ResidentRecordDetailView)
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        [HttpPost("{id}/plan/respond")]
        public async Task<IActionResult> RespondToPlanChange(int id, [FromBody] JsonElement body)
        {
            string action = ReadString(body, "action", "APPROVE");
            decimal? counterDailyRate = ReadNullableDecimal(body, "counterDailyRate");
            string? counterProductDetails = ReadNullableString(body, "counterProductDetails");
            string? notes = ReadNullableString(body, "notes");

            int rows = await RespondToPlanChangeSubscription(id, action, counterDailyRate, counterProductDetails, notes);
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found or action could not be processed." });
            }

            return Ok(new { message = $"Plan change response '{action}' processed successfully." });
        }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // 🛠️ SIMPLE BEGINNER-FRIENDLY JSON READERS
        // These small helpers make reading JSON completely safe and easy to read!

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_INT
        private static int ReadInt(JsonElement body, string key, int fallback = 0)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
                if (int.TryParse(prop.GetString(), out var val)) return val;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_INT

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_INT
        private static int? ReadNullableInt(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
                if (int.TryParse(prop.GetString(), out var val)) return val;
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_INT

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_DECIMAL
        private static decimal ReadDecimal(JsonElement body, string key, decimal fallback = 0m)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetDecimal();
                if (decimal.TryParse(prop.GetString(), out var val)) return val;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_DECIMAL

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_DECIMAL
        private static decimal? ReadNullableDecimal(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetDecimal();
                if (decimal.TryParse(prop.GetString(), out var val)) return val;
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_DECIMAL

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_STRING
        private static string ReadString(JsonElement body, string key, string fallback = "")
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? fallback;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_STRING

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_STRING
        private static string? ReadNullableString(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_STRING

        private readonly AttendanceController _attController;

        // 📌 FUNCTION 1: Get 1 subscription by ID
        // 📥 INPUT: id (subscription ID)
        // 💾 DATABASE: Simple 1-line queries
        // 📤 OUTPUT: Single subscription object
        // 📱 USED IN SCREEN: Resident Record & Provider Record Detail Views
        private async Task<dynamic?> ReadSubscription(int id)
        {

            // 1. Get the base subscription
            var sub = (dynamic?)await _context.Subscriptions
                .Where(row => row.SubscriptionId == id)
                .Select(row => new
                {
                    subscription_id = row.SubscriptionId,
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    address_id = row.AddressId,
                    start_date = row.StartDate,
                    schedule = row.Schedule,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime,
                    daily_rate = row.DailyRate,
                    product_details = row.ProductDetails,
                    status = row.Status,
                    created_at = row.CreatedAt,
                    pending_product_details = row.PendingProductDetails,
                    pending_daily_rate = row.PendingDailyRate,
                    plan_change_status = row.PlanChangeStatus,
                    plan_change_notes = row.PlanChangeNotes,
                    plan_change_requested_at = row.PlanChangeRequestedAt,
                    last_payment_date = row.LastPaymentDate,
                    payment_request_status = row.PaymentRequestStatus,
                    payment_requested_amount = row.PaymentRequestedAmount,
                    payment_requested_at = row.PaymentRequestedAt
                })
                .FirstOrDefaultAsync();

            if (sub == null) return null;
            int residentId = (int)sub.resident_id;
            int serviceId = (int)sub.service_id;
            int providerId = (int)sub.provider_id;

            // 2. Look up the resident's name and contact
            var resident = (dynamic?)await _context.Users
                .Where(row => row.UserId == residentId)
                .Select(row => new { user_name = row.UserName, contact_no = row.ContactNo })
                .FirstOrDefaultAsync();

            // 3. Look up the service name
            string serviceName = await _context.Services
                .Where(row => row.ServiceId == serviceId)
                .Select(row => row.Service)
                .FirstOrDefaultAsync() ?? "Service";

            // 4. Look up provider user id
            int? providerUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == providerId)
                .Select(row => (int?)row.UserId)
                .FirstOrDefaultAsync();

            // 5. Return clean object
            return new
            {
                SubscriptionId = (int)sub.subscription_id,
                RequestId = (int?)sub.request_id,
                ResidentId = (int)sub.resident_id,
                ResidentName = resident != null ? (string)resident.user_name : "Resident",
                ResidentContact = resident != null ? (string)resident.contact_no : "",
                ProviderId = (int)sub.provider_id,
                ProviderUserId = providerUserId,
                ServiceId = (int)sub.service_id,
                ServiceName = serviceName,
                ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                Schedule = (string)(sub.schedule ?? "Daily"),
                VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                DailyRate = (decimal)sub.daily_rate,
                StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                Status = (string)sub.status,
                CreatedAt = sub.created_at
            };
        }

        // 📌 FUNCTION 2: Get all subscriptions for a resident
        // 📥 INPUT: residentId (e.g. 1)
        // 💾 DATABASE:
        //    Step 1: SELECT * FROM Subscription WHERE resident_id = @residentId
        //    Step 2: Loop through each to get provider name, service name & attendance
        //    Step 3: Check if any neighbor on vacation delegated deliveries to this resident
        // 📤 OUTPUT: Complete list of active subscriptions for the resident's home screen
        // 📱 USED IN SCREEN: Resident Home, Activity, Schedule & Profile Screens
        private async Task<IEnumerable<dynamic>> GetByResidentSubscription(int residentId)
        {
            await _attController.ProcessAttendanceTimeouts();
            var resultList = new List<dynamic>();

            // STEP 1: Query resident's own active subscriptions

            var ownSubs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ResidentId == residentId && row.Status.ToUpper() != "CANCELLED")
                .OrderByDescending(row => row.SubscriptionId)
                .Select(row => new
                {
                    subscription_id = row.SubscriptionId,
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    address_id = row.AddressId,
                    start_date = row.StartDate,
                    schedule = row.Schedule,
                    visit_time = row.VisitTime,
                    visit_end_time = row.VisitEndTime,
                    daily_rate = row.DailyRate,
                    product_details = row.ProductDetails,
                    status = row.Status,
                    created_at = row.CreatedAt,
                    pending_product_details = row.PendingProductDetails,
                    pending_daily_rate = row.PendingDailyRate,
                    plan_change_status = row.PlanChangeStatus,
                    plan_change_notes = row.PlanChangeNotes,
                    plan_change_requested_at = row.PlanChangeRequestedAt,
                    last_payment_date = row.LastPaymentDate,
                    payment_request_status = row.PaymentRequestStatus,
                    payment_requested_amount = row.PaymentRequestedAmount,
                    payment_requested_at = row.PaymentRequestedAt
                })
                .ToListAsync()).ToList();

            // STEP 2: In a simple loop, fetch provider and attendance details
            foreach (var sub in ownSubs)
            {
                int subId = (int)sub.subscription_id;
                int provId = (int)sub.provider_id;
                int srvId = (int)sub.service_id;

                // Look up provider's name, user image, and rating
                var provUser = (dynamic?)await (from sp in _context.ServiceProviders
                join u in _context.Users on sp.UserId equals u.UserId
                where sp.ProviderId == provId
                select new { ProviderUserId = u.UserId, ProviderName = u.UserName, ProviderImage = u.UserImage, ProviderRating = ((decimal?)sp.Rating ?? 4.8m) })
                    .FirstOrDefaultAsync();

                // Look up service name (Milk, Newspaper, Garbage)
                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                // Look up today's visit status and attendance status
                var todayAtt = (dynamic?)await _context.AttendanceRecords
                    .Where(row => row.SubscriptionId == subId && row.AttendanceDate == _context.Clock.Today)
                    .Select(row => new { visit_status = row.VisitStatus, status = row.Status })
                    .FirstOrDefaultAsync();

                // Check subscription-specific provider leave before a general leave period.
                int providerUserId = provUser != null ? (int)provUser.ProviderUserId : 0;
                var provOos = (dynamic?)await (from oos in _context.OutOfStationPeriods
                from alt in _context.Alternates.Where(alt => oos.AlternateId == alt.AlternateId).DefaultIfEmpty()
                where oos.UserId == providerUserId && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate)
                orderby oos.SubscriptionId descending
                select new { OosAction = oos.Action, AlternateName = alt.Name, AlternatePhone = alt.Phone })
                    .FirstOrDefaultAsync();

                resultList.Add(new
                {
                    SubscriptionId = subId,
                    RequestId = (int?)sub.request_id,
                    ResidentId = (int)sub.resident_id,
                    ProviderId = provId,
                    ProviderUserId = provUser != null ? (int?)provUser.ProviderUserId : null,
                    ProviderName = provUser != null ? (string)provUser.ProviderName : "Provider",
                    ProviderImage = provUser != null ? (string)provUser.ProviderImage : null,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    Schedule = (string)(sub.schedule ?? "Daily"),
                    VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    DailyRate = (decimal)sub.daily_rate,
                    StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                    Status = (string)sub.status,
                    CreatedAt = sub.created_at,
                    PendingProductDetails = (string?)sub.pending_product_details,
                    PendingDailyRate = (decimal?)sub.pending_daily_rate,
                    PlanChangeStatus = (string)(sub.plan_change_status ?? "NONE"),
                    PlanChangeNotes = (string?)sub.plan_change_notes,
                    PlanChangeRequestedAt = sub.plan_change_requested_at,
                    LastPaymentDate = sub.last_payment_date,
                    PaymentRequestStatus = (string)(sub.payment_request_status ?? "NONE"),
                    PaymentRequestedAmount = (decimal)(sub.payment_requested_amount ?? 0.00m),
                    PaymentRequestedAt = sub.payment_requested_at,
                    ProviderRating = provUser != null ? (decimal)provUser.ProviderRating : 4.8m,
                    ProviderIsOutOfStation = provOos != null ? 1 : 0,
                    ProviderOosAction = provOos != null ? (string?)provOos.OosAction : null,
                    ProviderAlternateName = provOos != null ? (string?)provOos.AlternateName : null,
                    ProviderAlternatePhone = provOos != null ? (string?)provOos.AlternatePhone : null,
                    VisitStatus = todayAtt != null ? (string)todayAtt.visit_status : "UPCOMING",
                    AttendanceStatus = todayAtt != null ? (string)todayAtt.status : "PENDING",
                    TodayInstructions = todayAtt != null ? (string?)todayAtt.instructions : null,
                    IsDelegated = 0,
                    DelegatedFromResidentName = (string?)null,
                    DelegatedFromResidentPhone = (string?)null,
                    DelegatedFromResidentAddress = (string?)null,
                    AlternateUserId = (int?)null,
                    IsProviderDelegated = 0,
                    DelegatedFromProviderName = (string?)null
                });
            }

            // STEP 3: Check if any neighbor delegated deliveries to this resident

            var activeDelegations = ((IEnumerable<dynamic>)await (from oos in _context.OutOfStationPeriods
            join u in _context.Users on oos.UserId equals u.UserId
            where oos.UserRole == "RESIDENT" && oos.Action == "ALTERNATE" && oos.Status == "ACTIVE" && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate) && oos.AlternateUserId == residentId
            select new { OriginalResidentUserId = oos.UserId, DelegatedSubscriptionId = oos.SubscriptionId, OriginalResidentName = u.UserName, OriginalResidentPhone = u.ContactNo })
                .ToListAsync()).ToList();
            var addedDelegatedSubIds = new HashSet<int>();

            foreach (var del in activeDelegations)
            {
                int origUserId = (int)del.OriginalResidentUserId;
                int? delSubId = del.DelegatedSubscriptionId != null ? (int?)del.DelegatedSubscriptionId : null;
                string origName = (string)del.OriginalResidentName;
                string origPhone = (string)del.OriginalResidentPhone;

                // Get only the specific delegated subscription (or all if legacy null subscription_id)
                var neighborSubs = (IEnumerable<dynamic>)await _context.Subscriptions
                    .Where(row => row.ResidentId == origUserId && row.Status.ToUpper() != "CANCELLED" && (delSubId == null || row.SubscriptionId == delSubId))
                    .Select(row => new
                    {
                        subscription_id = row.SubscriptionId,
                        request_id = row.RequestId,
                        resident_id = row.ResidentId,
                        provider_id = row.ProviderId,
                        service_id = row.ServiceId,
                        address_id = row.AddressId,
                        start_date = row.StartDate,
                        schedule = row.Schedule,
                        visit_time = row.VisitTime,
                        visit_end_time = row.VisitEndTime,
                        daily_rate = row.DailyRate,
                        product_details = row.ProductDetails,
                        status = row.Status,
                        created_at = row.CreatedAt,
                        pending_product_details = row.PendingProductDetails,
                        pending_daily_rate = row.PendingDailyRate,
                        plan_change_status = row.PlanChangeStatus,
                        plan_change_notes = row.PlanChangeNotes,
                        plan_change_requested_at = row.PlanChangeRequestedAt,
                        last_payment_date = row.LastPaymentDate,
                        payment_request_status = row.PaymentRequestStatus,
                        payment_requested_amount = row.PaymentRequestedAmount,
                        payment_requested_at = row.PaymentRequestedAt
                    })
                    .ToListAsync();

                foreach (var nSub in neighborSubs)
                {
                    int nSubId = (int)nSub.subscription_id;
                    if (!addedDelegatedSubIds.Add(nSubId)) continue;
                    int nProvId = (int)nSub.provider_id;
                    int nSrvId = (int)nSub.service_id;

                    var provUser = (dynamic?)await (from sp in _context.ServiceProviders
                    join u in _context.Users on sp.UserId equals u.UserId
                    where sp.ProviderId == nProvId
                    select new { ProviderUserId = u.UserId, ProviderName = u.UserName, ProviderImage = u.UserImage, ProviderRating = ((decimal?)sp.Rating ?? 4.8m) })
                        .FirstOrDefaultAsync();

                    string serviceName = await _context.Services
                        .Where(row => row.ServiceId == nSrvId)
                        .Select(row => row.Service)
                        .FirstOrDefaultAsync() ?? "Service";

                    var todayAtt = (dynamic?)await _context.AttendanceRecords
                        .Where(row => row.SubscriptionId == nSubId && row.AttendanceDate == _context.Clock.Today)
                        .Select(row => new { visit_status = row.VisitStatus, status = row.Status })
                        .FirstOrDefaultAsync();

                    resultList.Add(new
                    {
                        SubscriptionId = nSubId,
                        RequestId = (int?)nSub.request_id,
                        ResidentId = (int)nSub.resident_id,
                        ProviderId = nProvId,
                        ProviderUserId = provUser != null ? (int?)provUser.ProviderUserId : null,
                        ProviderName = provUser != null ? (string)provUser.ProviderName : "Provider",
                        ProviderImage = provUser != null ? (string)provUser.ProviderImage : null,
                        ServiceId = nSrvId,
                        ServiceName = serviceName,
                        ProductDetails = (string)(nSub.product_details ?? "Daily Service"),
                        Schedule = (string)(nSub.schedule ?? "Daily"),
                        VisitTime = (string)(nSub.visit_time?.ToString() ?? "07:00 AM"),
                        VisitEndTime = (string)(nSub.visit_end_time?.ToString() ?? "08:00 AM"),
                        DailyRate = (decimal)nSub.daily_rate,
                        StartDate = nSub.start_date != null ? Convert.ToDateTime(nSub.start_date).ToString("yyyy-MM-dd") : null,
                        Status = (string)nSub.status,
                        CreatedAt = nSub.created_at,
                        PendingProductDetails = (string?)nSub.pending_product_details,
                        PendingDailyRate = (decimal?)nSub.pending_daily_rate,
                        PlanChangeStatus = (string)(nSub.plan_change_status ?? "NONE"),
                        PlanChangeNotes = (string?)nSub.plan_change_notes,
                        PlanChangeRequestedAt = nSub.plan_change_requested_at,
                        LastPaymentDate = nSub.last_payment_date,
                        PaymentRequestStatus = (string)(nSub.payment_request_status ?? "NONE"),
                        PaymentRequestedAmount = (decimal)(nSub.payment_requested_amount ?? 0.00m),
                        PaymentRequestedAt = nSub.payment_requested_at,
                        ProviderRating = provUser != null ? (decimal)provUser.ProviderRating : 4.8m,
                        ProviderIsOutOfStation = 0,
                        ProviderOosAction = (string?)null,
                        ProviderAlternateName = (string?)null,
                        ProviderAlternatePhone = (string?)null,
                        VisitStatus = todayAtt != null ? (string)todayAtt.visit_status : "UPCOMING",
                        AttendanceStatus = todayAtt != null ? (string)todayAtt.status : "PENDING",
                        TodayInstructions = todayAtt != null ? (string?)todayAtt.instructions : null,
                        IsDelegated = 1,
                        DelegatedFromResidentName = origName,
                        DelegatedFromResidentPhone = origPhone,
                        DelegatedFromResidentAddress = "Same Building",
                        AlternateUserId = (int?)residentId,
                        IsProviderDelegated = 0,
                        DelegatedFromProviderName = (string?)null
                    });
                }
            }

            return resultList;
        }
    }
}
