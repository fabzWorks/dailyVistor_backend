// Resident aur provider ki active services aur subscription changes ke API routes.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // Subscription => resident aur provider ki delivery subscriptions sambhalta hai.
    // 1. GetById ek subscription ki details Payments screen ko deta hai.
    // 2. GetByResident aur GetByProvider dashboard par subscriptions list karte hain.
    // 3. Create subscription save karta hai. UpdateStatus status badalta hai.
    // 4. Cancel pehle unpaid bill check karta hai, phir dono users ko notify karta hai.
    // 5. UpdatePlan, RequestPlanChange aur RespondToPlanChange plan ke changes save karte hain.
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/subscriptions")]
    public partial class SubscriptionController : ControllerBase
    {
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public SubscriptionController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER

        // SEARCH ID: SUBSCRIPTION_LIST
        // Ek subscription ki details aur related data deta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/subscription/{id}
        // Endpoint: GET /api/subscriptions/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
        try
        {
            var subscription = await _context.Subscriptions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SubscriptionId == id);

            if (subscription == null)
            {
                return NotFound(new { message = "Subscription not found" });
            }

            var resident = await _context.Users
                .Where(u => u.UserId == subscription.ResidentId)
                .Select(u => new { u.UserName, u.ContactNo })
                .FirstOrDefaultAsync();
            string serviceName = await GetServiceName(subscription.ServiceId) ?? "Service";
            int? providerUserId = await _context.ServiceProviders
                .Where(p => p.ProviderId == subscription.ProviderId)
                .Select(p => (int?)p.UserId)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                subscription.SubscriptionId,
                subscription.RequestId,
                subscription.ResidentId,
                ResidentName = resident != null ? resident.UserName : "Resident",
                ResidentContact = resident != null ? resident.ContactNo : "",
                subscription.ProviderId,
                ProviderUserId = providerUserId,
                subscription.ServiceId,
                ServiceName = serviceName,
                ProductDetails = subscription.ProductDetails ?? "Daily Service",
                Schedule = subscription.Schedule ?? "Daily",
                VisitTime = subscription.VisitTime ?? "07:00 AM",
                VisitEndTime = subscription.VisitEndTime ?? "08:00 AM",
                subscription.DailyRate,
                subscription.BillingCycle,
                StartDate = subscription.StartDate.ToString("yyyy-MM-dd"),
                subscription.Status,
                subscription.CreatedAt
            });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_LIST

        // SEARCH ID: SUBSCRIPTION_LIST
        // Resident ki subscriptions list karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/subscription/resident/{residentId}
        // Endpoint: GET /api/subscriptions/resident/{residentId}
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
        try
        {
            var subs = await GetByResidentSubscription(residentId);
            return Ok(subs);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_LIST

        // SEARCH ID: SUBSCRIPTION_LIST
        // Provider ki subscriptions list karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/subscription/provider/{providerId}
        // Endpoint: GET /api/subscriptions/provider/{providerId}
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
        try
        {
            var subs = await GetByProviderSubscription(providerId);
            return Ok(subs);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_LIST

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_CREATE
        // Subscription create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/subscription
        // Endpoint: POST /api/subscriptions
        public async Task<IActionResult> Create([FromBody] JsonElement body)
        {
        try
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
            string billingCycle = ReadString(body, "billingCycle", "MONTHLY").Trim().ToUpperInvariant();
            if (billingCycle is not ("MONTHLY" or "WEEKLY" or "DAILY"))
            {
                return BadRequest(new { message = "Billing cycle must be MONTHLY, WEEKLY, or DAILY." });
            }
            int? requestId = ReadNullableInt(body, "requestId");

            // 2. Save new subscription to database
            int subId = await InsertSubscription(
                requestId, residentId, providerId, serviceId,
                productDetails, schedule, visitTime, visitEndTime, dailyRate, billingCycle
            );

            // 3. Return response
            return Ok(new { message = "Subscription activated successfully!", subscriptionId = subId });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_CREATE

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_UPDATE_STATUS
        // Subscription ka status update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/subscription/{id}/status
        // Endpoint: PUT /api/subscriptions/{id}/status
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
        try
        {
            // If cancelling via status endpoint, verify unpaid dues first
            if (status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase))
            {
                var unpaid = await GetUnpaidSummary(id);
                if (unpaid.HasValue && unpaid.Value.UnpaidAmount > 0)
                {
                    return BadRequest(new
                    {
                        message = $"Cannot cancel subscription. Outstanding balance of Rs. {unpaid.Value.UnpaidAmount} must be cleared first.",
                        unpaidAmount = unpaid.Value.UnpaidAmount,
                        unpaidDays = unpaid.Value.UnpaidDays
                    });
                }
            }

            await UpdateStatusSubscription(id, status);
            return Ok(new { message = $"Subscription status updated to {status}" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_UPDATE_STATUS

        // SEARCH ID: SUBSCRIPTION_CANCEL
        // Subscription cancel karne ki conditions check karke cancellation process karta hai.
        // Frontend: Shared Subscription Payments.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/subscription/{id}/cancel
        // Endpoint: POST /api/subscriptions/{id}/cancel
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
        try
        {
            var unpaid = await GetUnpaidSummary(id);
            if (unpaid.HasValue && unpaid.Value.UnpaidAmount > 0)
            {
                return BadRequest(new
                {
                    message = $"Cannot cancel subscription. Outstanding balance of Rs. {unpaid.Value.UnpaidAmount} must be cleared first.",
                    unpaidAmount = unpaid.Value.UnpaidAmount,
                    unpaidDays = unpaid.Value.UnpaidDays
                });
            }

            var subscription = await _context.Subscriptions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SubscriptionId == id);
            if (subscription == null)
            {
                return NotFound(new { message = "Subscription not found." });
            }

            var resident = await GetResidentContact(subscription.ResidentId);
            string residentName = resident != null ? resident.UserName : "Resident";
            string serviceName = await GetServiceName(subscription.ServiceId) ?? "Service";
            int? providerUserId = await _context.ServiceProviders
                .Where(p => p.ProviderId == subscription.ProviderId)
                .Select(p => (int?)p.UserId)
                .FirstOrDefaultAsync();

            int rows = await CancelSubscription(id);
            if (rows == 0)
            {
                return NotFound(new { message = "Subscription not found." });
            }

            _context.Notifications.Add(new Notification
            {
                UserId = subscription.ResidentId,
                Title = "Subscription Cancelled",
                Message = $"Your subscription for {serviceName} has been cancelled. All dues were settled.",
                Type = "VISIT"
            });

            if (providerUserId.HasValue && providerUserId.Value > 0)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = providerUserId.Value,
                    Title = "Subscription Cancelled",
                    Message = $"The subscription for {serviceName} with resident {residentName} has been cancelled.",
                    Type = "VISIT"
                });
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Subscription cancelled successfully. All cards will be removed." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_CANCEL

        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        // Subscription ke products, rate aur schedule update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/subscription/{id}/plan
        // Endpoint: PUT /api/subscriptions/{id}/plan
        public async Task<IActionResult> UpdatePlan(int id, [FromBody] JsonElement body)
        {
        try
        {
            decimal dailyRate = ReadDecimal(body, "dailyRate", 0m);
            string productDetails = ReadString(body, "productDetails", "");
            string? schedule = ReadNullableString(body, "schedule");
            string? visitTime = ReadNullableString(body, "visitTime");
            string? visitEndTime = ReadNullableString(body, "visitEndTime");

            await UpdatePlanSubscription(id, dailyRate, productDetails, schedule, visitTime, visitEndTime);
            return Ok(new { message = "Subscription plan updated successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        // Subscription plan ke product ya rate change ki request save karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/subscription/{id}/plan/request
        // Endpoint: POST /api/subscriptions/{id}/plan/request
        public async Task<IActionResult> RequestPlanChange(int id, [FromBody] JsonElement body)
        {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT
        // Plan change ka provider response ya counter offer save karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/subscription/{id}/plan/respond
        // Endpoint: POST /api/subscriptions/{id}/plan/respond
        public async Task<IActionResult> RespondToPlanChange(int id, [FromBody] JsonElement body)
        {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SUBSCRIPTION_PLAN_EDIT

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_INT
        // JSON se poora number parhta hai.
        // Endpoint: Backend helper.
        private static int ReadInt(JsonElement body, string key, int fallback = 0)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                {
                    return prop.GetInt32();
                }
                if (int.TryParse(prop.GetString(), out var val))
                {
                    return val;
                }
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_INT

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_INT
        // Optional poora number JSON se parhta hai.
        // Endpoint: Backend helper.
        private static int? ReadNullableInt(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number)
                {
                    return prop.GetInt32();
                }
                if (int.TryParse(prop.GetString(), out var val))
                {
                    return val;
                }
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_INT

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_DECIMAL
        // JSON se decimal number parhta hai.
        // Endpoint: Backend helper.
        private static decimal ReadDecimal(JsonElement body, string key, decimal fallback = 0m)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                {
                    return prop.GetDecimal();
                }
                if (decimal.TryParse(prop.GetString(), out var val))
                {
                    return val;
                }
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_DECIMAL

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_DECIMAL
        // Optional decimal number JSON se parhta hai.
        // Endpoint: Backend helper.
        private static decimal? ReadNullableDecimal(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number)
                {
                    return prop.GetDecimal();
                }
                if (decimal.TryParse(prop.GetString(), out var val))
                {
                    return val;
                }
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_DECIMAL

        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_STRING
        // JSON se text value parhta hai.
        // Endpoint: Backend helper.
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
        // Optional text value JSON se parhta hai.
        // Endpoint: Backend helper.
        private static string? ReadNullableString(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
            return null;
        }
        // SEARCH ID: BACKEND_SUBSCRIPTION_CONTROLLER_SUBSCRIPTION_CONTROLLER_READ_NULLABLE_STRING

        private async Task<(decimal UnpaidAmount, int UnpaidDays)?> GetUnpaidSummary(int subscriptionId)
        {
            var subscription = await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .Select(row => new { row.DailyRate, row.StartDate, row.LastPaymentDate })
                .FirstOrDefaultAsync();
            if (subscription == null) return null;

            var billable = _context.AttendanceRecords.Where(row => row.SubscriptionId == subscriptionId
                && row.Status == "PRESENT" && (row.IsSkipped == null || row.IsSkipped == false));
            int unpaidDays = await billable.CountAsync(row => subscription.LastPaymentDate == null
                || row.AttendanceDate > subscription.LastPaymentDate);
            decimal totalPaid = await _context.Payments
                .Where(row => row.SubscriptionId == subscriptionId && row.Status == "PAID"
                    && (row.PaymentDate == null || row.PaymentDate >= subscription.StartDate))
                .SumAsync(row => (decimal?)row.TotalAmount) ?? 0m;
            int settledDays = await _context.AttendanceRecords.CountAsync(row => row.SubscriptionId == subscriptionId
                && row.Status == "PRESENT" && (row.IsSkipped == null || row.IsSkipped == false)
                && subscription.LastPaymentDate != null && row.AttendanceDate <= subscription.LastPaymentDate);
            decimal credit = Math.Max(0m, totalPaid - settledDays * subscription.DailyRate);
            decimal unpaidAmount = Math.Max(0m, unpaidDays * subscription.DailyRate - credit);
            return (unpaidAmount, unpaidDays);
        }

        // Resident ki subscriptions aur related delivery details parhta hai.
        // Endpoint: Backend helper.
        private async Task<List<object>> GetByResidentSubscription(int residentId)
        {
            var resultList = new List<object>();

            // STEP 1: Query resident's own active subscriptions

            var ownSubs = await _context.Subscriptions
                .AsNoTracking()
                .Where(row => row.ResidentId == residentId && row.Status.ToUpper() != "CANCELLED")
                .OrderByDescending(row => row.SubscriptionId)
                .ToListAsync();

            // STEP 2: In a simple loop, fetch provider and attendance details
            foreach (var sub in ownSubs)
            {
                int subId = sub.SubscriptionId;
                int provId = sub.ProviderId;
                int srvId = sub.ServiceId;

                // Look up provider's name, user image, and rating
                var provUser = await (from sp in _context.ServiceProviders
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
                var todayAtt = await GetTodayAttendance(subId);

                // Check subscription-specific provider leave before a general leave period.
                int providerUserId = provUser != null ? provUser.ProviderUserId : 0;
                var provOos = await (from oos in _context.OutOfStationPeriods
                from alt in _context.Alternates.Where(alt => oos.AlternateId == alt.AlternateId).DefaultIfEmpty()
                where oos.UserId == providerUserId && oos.UserRole == "PROVIDER" && oos.Status == "ACTIVE" && (oos.SubscriptionId == null || oos.SubscriptionId == subId) && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate)
                orderby oos.SubscriptionId descending
                select new { OosAction = oos.Action, AlternateName = alt.Name, AlternatePhone = alt.Phone })
                    .FirstOrDefaultAsync();

                resultList.Add(new
                {
                    SubscriptionId = subId,
                    RequestId = sub.RequestId,
                    ResidentId = sub.ResidentId,
                    ProviderId = provId,
                    ProviderUserId = provUser?.ProviderUserId,
                    ProviderName = provUser != null ? provUser.ProviderName : "Provider",
                    ProviderImage = provUser != null ? provUser.ProviderImage : null,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProductDetails = sub.ProductDetails ?? "Daily Service",
                    Schedule = sub.Schedule ?? "Daily",
                    VisitTime = sub.VisitTime ?? "07:00 AM",
                    VisitEndTime = sub.VisitEndTime ?? "08:00 AM",
                    DailyRate = sub.DailyRate,
                    BillingCycle = sub.BillingCycle,
                    StartDate = sub.StartDate.ToString("yyyy-MM-dd"),
                    Status = sub.Status,
                    CreatedAt = sub.CreatedAt,
                    PendingProductDetails = sub.PendingProductDetails,
                    PendingDailyRate = sub.PendingDailyRate,
                    PlanChangeStatus = sub.PlanChangeStatus ?? "NONE",
                    PlanChangeNotes = sub.PlanChangeNotes,
                    PlanChangeRequestedAt = sub.PlanChangeRequestedAt,
                    LastPaymentDate = sub.LastPaymentDate,
                    PaymentRequestStatus = sub.PaymentRequestStatus ?? "NONE",
                    PaymentRequestedAmount = sub.PaymentRequestedAmount ?? 0.00m,
                    PaymentRequestedAt = sub.PaymentRequestedAt,
                    ProviderRating = provUser != null ? provUser.ProviderRating : 4.8m,
                    ProviderIsOutOfStation = provOos != null ? 1 : 0,
                    ProviderOosAction = provOos != null ? provOos.OosAction : null,
                    ProviderAlternateName = provOos != null ? provOos.AlternateName : null,
                    ProviderAlternatePhone = provOos != null ? provOos.AlternatePhone : null,
                    VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                    AttendanceStatus = todayAtt != null ? todayAtt.Status : "PENDING",
                    TodayInstructions = todayAtt?.Instructions,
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

            var activeDelegations = await (from oos in _context.OutOfStationPeriods
            join u in _context.Users on oos.UserId equals u.UserId
            where oos.UserRole == "RESIDENT" && oos.Action == "ALTERNATE" && oos.Status == "ACTIVE" && (_context.Clock.Today >= oos.StartDate && _context.Clock.Today <= oos.EndDate) && oos.AlternateUserId == residentId
            select new { OriginalResidentUserId = oos.UserId, DelegatedSubscriptionId = oos.SubscriptionId, OriginalResidentName = u.UserName, OriginalResidentPhone = u.ContactNo })
                .ToListAsync();
            var addedDelegatedSubIds = new HashSet<int>();

            foreach (var del in activeDelegations)
            {
                int origUserId = del.OriginalResidentUserId;
                int? delSubId = del.DelegatedSubscriptionId;
                string origName = del.OriginalResidentName;
                string? origPhone = del.OriginalResidentPhone;

                // Get only the specific delegated subscription (or all if legacy null subscription_id)
                var neighborSubs = await _context.Subscriptions
                    .AsNoTracking()
                    .Where(row => row.ResidentId == origUserId && row.Status.ToUpper() != "CANCELLED" && (delSubId == null || row.SubscriptionId == delSubId))
                    .ToListAsync();

                foreach (var nSub in neighborSubs)
                {
                    int nSubId = nSub.SubscriptionId;
                    if (!addedDelegatedSubIds.Add(nSubId))
                    {
                        continue;
                    }
                    int nProvId = nSub.ProviderId;
                    int nSrvId = nSub.ServiceId;

                    var provUser = await (from sp in _context.ServiceProviders
                    join u in _context.Users on sp.UserId equals u.UserId
                    where sp.ProviderId == nProvId
                    select new { ProviderUserId = u.UserId, ProviderName = u.UserName, ProviderImage = u.UserImage, ProviderRating = ((decimal?)sp.Rating ?? 4.8m) })
                        .FirstOrDefaultAsync();

                    string serviceName = await _context.Services
                        .Where(row => row.ServiceId == nSrvId)
                        .Select(row => row.Service)
                        .FirstOrDefaultAsync() ?? "Service";

                    var todayAtt = await GetTodayAttendance(nSubId);

                    resultList.Add(new
                    {
                        SubscriptionId = nSubId,
                        RequestId = nSub.RequestId,
                        ResidentId = nSub.ResidentId,
                        ProviderId = nProvId,
                        ProviderUserId = provUser?.ProviderUserId,
                        ProviderName = provUser != null ? provUser.ProviderName : "Provider",
                        ProviderImage = provUser != null ? provUser.ProviderImage : null,
                        ServiceId = nSrvId,
                        ServiceName = serviceName,
                        ProductDetails = nSub.ProductDetails ?? "Daily Service",
                        Schedule = nSub.Schedule ?? "Daily",
                        VisitTime = nSub.VisitTime ?? "07:00 AM",
                        VisitEndTime = nSub.VisitEndTime ?? "08:00 AM",
                        DailyRate = nSub.DailyRate,
                        BillingCycle = nSub.BillingCycle,
                        StartDate = nSub.StartDate.ToString("yyyy-MM-dd"),
                        Status = nSub.Status,
                        CreatedAt = nSub.CreatedAt,
                        PendingProductDetails = nSub.PendingProductDetails,
                        PendingDailyRate = nSub.PendingDailyRate,
                        PlanChangeStatus = nSub.PlanChangeStatus ?? "NONE",
                        PlanChangeNotes = nSub.PlanChangeNotes,
                        PlanChangeRequestedAt = nSub.PlanChangeRequestedAt,
                        LastPaymentDate = nSub.LastPaymentDate,
                        PaymentRequestStatus = nSub.PaymentRequestStatus ?? "NONE",
                        PaymentRequestedAmount = nSub.PaymentRequestedAmount ?? 0.00m,
                        PaymentRequestedAt = nSub.PaymentRequestedAt,
                        ProviderRating = provUser != null ? provUser.ProviderRating : 4.8m,
                        ProviderIsOutOfStation = 0,
                        ProviderOosAction = (string?)null,
                        ProviderAlternateName = (string?)null,
                        ProviderAlternatePhone = (string?)null,
                        VisitStatus = todayAtt != null ? todayAtt.VisitStatus : "UPCOMING",
                        AttendanceStatus = todayAtt != null ? todayAtt.Status : "PENDING",
                        TodayInstructions = todayAtt?.Instructions,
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
