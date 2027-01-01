// Service booking requests create karta hai aur resident aur provider ki lists deta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using fyp2.Data;
using System.Text.Json;
using System.Globalization;

namespace fyp2.Controllers
{
    // Handles the flow of:
    // 1. Resident sending a service request to a provider (Milkman, Newspaper, etc.)
    // 2. Provider viewing pending requests
    // 3. Provider accepting request -> creates active Subscription
    // 4. Provider rejecting request -> notifies resident
    [ApiController]
    [Route("api/[controller]")]
    public partial class ServiceRequestController : ControllerBase
    {

        private readonly ClockReading _clock;

        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public ServiceRequestController(AppDbContext context, ClockReading clock)
        {
            _clock = clock;
            _context = context;
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER

        // SEARCH ID: REQUEST_SERVICE_SEND
        // DATABASE: ServiceProvider, Service, ServiceRequest, User, Notification.
        // Resident ki new service request validate aur save karta hai.
        // Frontend: Resident Request Service.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/servicerequest
        // Endpoint: POST /api/servicerequest/create
        // Endpoint: POST /api/residents/service-request
        [HttpPost]
        [HttpPost("create")]
        [HttpPost("/api/residents/service-request")]
        public async Task<IActionResult> CreateServiceRequest([FromBody] JsonElement body)
        {
            // STEP 1: READ INPUT PARAMETERS SAFELY FROM JSON BODY
            int residentId = ReadInt(body, "residentId", "ResidentId");
            int providerId = ReadInt(body, "providerId", "ProviderId");
            string serviceType = ReadString(body, "serviceType", "ServiceType");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {

                // STEP 2: FIND EXACT PROVIDER ID (CHECK provider_id FIRST, FALLBACK TO user_id ONLY IF NOT FOUND)
                int actualProvId = await _context.ServiceProviders
                    .Where(row => row.ProviderId == providerId)
                    .Select(row => row.ProviderId)
                    .FirstOrDefaultAsync();
                if (actualProvId <= 0)
                {
                    actualProvId = await _context.ServiceProviders
                        .Where(row => row.UserId == providerId)
                        .Select(row => row.ProviderId)
                        .FirstOrDefaultAsync();
                }
                if (actualProvId > 0)
                {
                    providerId = actualProvId;
                }

                await using var transaction = await _context.Database.BeginTransactionAsync();
                if (await _context.LockBookableProvider(providerId) == 0)
                    return Conflict(new { message = "This visitor is no longer taking subscriptions." });

                // STEP 3: FIND SERVICE ID (FROM PROVIDER OR SERVICE NAME)
                int provServiceId = await _context.ServiceProviders
                    .Where(row => row.ProviderId == providerId)
                    .Select(row => row.ServiceId)
                    .FirstOrDefaultAsync();
                int serviceId = provServiceId > 0 ? provServiceId : 1;

                if (provServiceId <= 0 && !string.IsNullOrWhiteSpace(serviceType))
                {

                    var foundId = await _context.Services
                        .Where(row => row.Service == serviceType.Trim())
                        .Select(row => (int?)row.ServiceId)
                        .FirstOrDefaultAsync();
                    if (foundId.HasValue)
                    {
                        serviceId = foundId.Value;
                    }
                    else
                    {
                        string search = $"%{serviceType.Trim()}%";
                        var altId = await _context.Services.Where(item => EF.Functions.Like(item.Service, search))
                            .Select(item => (int?)item.ServiceId).FirstOrDefaultAsync();
                        if (altId.HasValue)
                        {
                            serviceId = altId.Value;
                        }
                    }
                }

                // STEP 4: PARSE START DATE, DAYS, AND DELIVERY TIME WINDOW
                string startDate = ReadDate(body, "startDate", "StartDate");
                DateTime requestedStartDate = DateTime.ParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                int recommendationId = ReadInt(body, "recommendationId", "RecommendationId");
                if (recommendationId > 0)
                {
                    var recommendation = await _context.Recommendations.AsNoTracking()
                        .FirstOrDefaultAsync(r => r.RecommendationId == recommendationId
                            && r.RecipientUserId == residentId && r.ProviderId == providerId);
                    if (recommendation == null) return BadRequest(new { message = "This recommendation is unavailable for the selected visitor." });
                    if (recommendation.ServiceStartOn > requestedStartDate)
                        return BadRequest(new { message = $"Choose a service start date on or after {recommendation.ServiceStartOn:dd MMM yyyy}." });
                }
                int adId = ReadInt(body, "advertisementNotificationId", "AdvertisementNotificationId");
                if (adId > 0)
                {
                    bool canBookAd = await _context.Notifications.AnyAsync(n => n.NotificationId == adId
                        && n.UserId == residentId && n.ProviderId == providerId
                        && (n.Type == RatingAdvertisementController.NotificationType
                            || (n.Type == SimpleAdvertisementController.NotificationType
                                && _context.ServiceProviders.Any(p => p.ProviderId == providerId && p.SimpleAdActive))));
                    if (!canBookAd) return Conflict(new { message = "This ad is no longer available." });

                    bool alreadyBooked = await _context.ServiceRequests.AnyAsync(r => r.ResidentId == residentId
                        && r.ProviderId == providerId && r.Status == "PENDING")
                        || await _context.Subscriptions.AnyAsync(s => s.ResidentId == residentId && s.ProviderId == providerId
                            && (s.Status == "ACTIVE" || s.Status == "PAUSED"));
                    if (alreadyBooked) return Conflict(new { message = "You already have a pending request or subscription with this visitor." });
                }
                string selectedDays = ReadDaysList(body, "selectedDays", "SelectedDays");
                string fromTime = NormalizeTimeTo24Hour(ReadString(body, "fromTime", "FromTime"), "06:00:00");
                string toTime = NormalizeTimeTo24Hour(ReadString(body, "toTime", "ToTime"), "11:00:00");
                string notes = ReadString(body, "notes", "Notes");
                string? safeNotes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 500 ? notes.Substring(0, 500) : notes);

                // STEP 5: SAVE TO DATABASE (TABLE: ServiceRequest)
                // SEARCH ID: REQUEST_SERVICE_DATABASE_INSERT
                // RELATED SEARCH ID: REQUEST_SERVICE_SEND
                var request = new ServiceRequest
                {
                    ResidentId = residentId,
                    ProviderId = providerId,
                    ServiceId = serviceId,
                    StartDate = requestedStartDate,
                    SelectedDays = selectedDays,
                    FromTime = TimeSpan.Parse(fromTime, CultureInfo.InvariantCulture),
                    ToTime = TimeSpan.Parse(toTime, CultureInfo.InvariantCulture),
                    Status = "PENDING",
                    Notes = safeNotes
                };
                _context.ServiceRequests.Add(request);
                // STEP 6: SEND IN-APP NOTIFICATION TO THE PROVIDER
                int providerUserId = await _context.ServiceProviders.Where(p => p.ProviderId == providerId)
                    .Select(p => p.UserId).SingleAsync();
                string residentName = await _context.Users.Where(u => u.UserId == residentId)
                    .Select(u => u.UserName).FirstOrDefaultAsync() ?? "Resident";
                _context.Notifications.Add(new Notification
                {
                    UserId = providerUserId,
                    Title = "New Service Request",
                    Message = $"{residentName} sent a subscription request starting on {startDate}.",
                    Type = "REQUEST",
                });
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // STEP 7: RETURN SUCCESS RESPONSE
                return StatusCode(201, new
                {
                    message = "Service request sent successfully",
                    requestId = request.RequestId,
                    status = "PENDING"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Service request failed: " + ex.Message });
            }
        }
        // SEARCH ID: REQUEST_SERVICE_SEND

        // SEARCH ID: REQUEST_SERVICE_LIST
        // DATABASE: ServiceRequest, User, Address, Service, ServiceProvider.
        // Provider ki incoming service requests list karta hai.
        // Frontend: Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/servicerequest/provider/{providerId}
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {

            // 1. Get service requests strictly for this provider_id (never collide with another provider's user_id)

            var rawRequests = ((IEnumerable<dynamic>)await _context.ServiceRequests
                .Where(sr => sr.ProviderId == providerId)
                .OrderByDescending(sr => sr.RequestId)
                .Select(sr => new
                {
                    request_id = sr.RequestId,
                    resident_id = sr.ResidentId,
                    provider_id = sr.ProviderId,
                    service_id = sr.ServiceId,
                    start_date = sr.StartDate,
                    address_id = sr.AddressId,
                    selected_days = sr.SelectedDays,
                    from_time = sr.FromTime,
                    to_time = sr.ToTime,
                    status = sr.Status,
                    notes = sr.Notes,
                    created_at = sr.CreatedAt
                })
                .ToListAsync()).ToList();
            var result = new List<dynamic>();

            // 2. In a simple loop, look up resident name, address, and service name
            foreach (var r in rawRequests)
            {
                int resId = (int)r.resident_id;
                int srvId = (int)r.service_id;

                var resident = (dynamic?)await _context.Users
                    .Where(row => row.UserId == resId)
                    .Select(row => new { user_name = row.UserName, contact_no = row.ContactNo })
                    .FirstOrDefaultAsync();

                var address = (dynamic?)await _context.Addresses
                    .Where(row => row.UserId == resId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { area = row.Area })
                    .FirstOrDefaultAsync();

                string resArea = "Islamabad";
                if (address != null)
                {
                    try { if (address.area != null)
                    {
                        resArea = (string)address.area;
                    } } catch {}
                }

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                result.Add(new
                {
                    RequestId = (int)r.request_id,
                    ResidentId = resId,
                    ResidentName = resident != null ? (string)resident.user_name : "Resident",
                    ResidentContact = resident != null ? (string)resident.contact_no : "",
                    ResidentAddress = resArea,
                    ProviderId = (int)r.provider_id,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                    SelectedDays = (string)(r.selected_days ?? "Daily"),
                    FromTime = (string)(r.from_time?.ToString() ?? "07:00 AM"),
                    ToTime = (string)(r.to_time?.ToString() ?? "08:00 AM"),
                    Status = (string)r.status,
                    Notes = (string)(r.notes ?? ""),
                    CreatedAt = r.created_at
                });
            }

            return Ok(result);
        }
        // SEARCH ID: REQUEST_SERVICE_LIST
        // DATABASE: ServiceRequest, ServiceProvider, User, Service, Address.
        // Resident ki service requests list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/servicerequest/resident/{residentId}
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {

            // 1. Get service requests sent by this resident

            var rawRequests = ((IEnumerable<dynamic>)await _context.ServiceRequests
                .Where(row => row.ResidentId == residentId)
                .OrderByDescending(row => row.RequestId)
                .Select(row => new
                {
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    start_date = row.StartDate,
                    address_id = row.AddressId,
                    selected_days = row.SelectedDays,
                    from_time = row.FromTime,
                    to_time = row.ToTime,
                    status = row.Status,
                    notes = row.Notes,
                    created_at = row.CreatedAt
                })
                .ToListAsync()).ToList();
            var result = new List<dynamic>();

            // 2. In a simple loop, look up provider name and service name
            foreach (var r in rawRequests)
            {
                int provId = (int)r.provider_id;
                int srvId = (int)r.service_id;

                var provider = (dynamic?)await (from sp in _context.ServiceProviders
                join u in _context.Users on sp.UserId equals u.UserId
                where sp.ProviderId == provId
                select new { user_name = u.UserName, contact_no = u.ContactNo })
                    .FirstOrDefaultAsync();

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                result.Add(new
                {
                    RequestId = (int)r.request_id,
                    ResidentId = (int)r.resident_id,
                    ProviderId = provId,
                    ProviderName = provider != null ? (string)provider.user_name : "Service Provider",
                    ProviderContact = provider != null ? (string)provider.contact_no : "",
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                    SelectedDays = (string)(r.selected_days ?? "Daily"),
                    FromTime = (string)(r.from_time?.ToString() ?? "07:00 AM"),
                    ToTime = (string)(r.to_time?.ToString() ?? "08:00 AM"),
                    Status = (string)r.status,
                    Notes = (string)(r.notes ?? ""),
                    CreatedAt = r.created_at
                });
            }

            return Ok(result);
        }
        // SEARCH ID: REQUEST_SERVICE_LIST

        // SEARCH ID: REQUEST_SERVICE_REJECT
        // DATABASE: ServiceRequest, Service, ServiceProvider, User, Notification.
        // Provider ki taraf se service request reject karta hai.
        // Frontend: Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/servicerequest/{requestId}/reject
        [HttpPost("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId)
        {
            var req = (dynamic?)await _context.ServiceRequests
                .Where(row => row.RequestId == requestId)
                .Select(row => new
                {
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    start_date = row.StartDate,
                    address_id = row.AddressId,
                    selected_days = row.SelectedDays,
                    from_time = row.FromTime,
                    to_time = row.ToTime,
                    status = row.Status,
                    notes = row.Notes,
                    created_at = row.CreatedAt
                })
                .FirstOrDefaultAsync();
            if (req == null)
            {
                return NotFound(new { message = "Service request not found." });
            }
            if (((string)req.status).ToUpperInvariant() != "PENDING")
            {
                return Conflict(new { message = $"Cannot reject request. It is already {req.status}." });
            }

            int srvId = (int)req.service_id;
            int provId = (int)req.provider_id;

            string serviceName = await _context.Services
                .Where(row => row.ServiceId == srvId)
                .Select(row => row.Service)
                .FirstOrDefaultAsync() ?? "Service";

            int provUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == provId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();

            string providerName = await _context.Users
                .Where(row => row.UserId == provUserId)
                .Select(row => row.UserName)
                .FirstOrDefaultAsync() ?? "Service Provider";

            await using var transaction = await _context.Database.BeginTransactionAsync();
            // Mark request as REJECTED atomically (only if still PENDING)
            int rowsRejected = await _context.ServiceRequests
                .Where(row => row.RequestId == requestId && row.Status == "PENDING")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "REJECTED"));
            if (rowsRejected == 0)
            {
                return Conflict(new { message = "Cannot reject request. It is no longer pending." });
            }

            // Notify resident that request was declined
            var notification = new Notification
            {
                UserId = (int)req.resident_id,
                Title = "Service Request Declined",
                Message = $"{providerName} was unable to accept your {serviceName} request.",
                Type = "REQUEST"
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Request rejected." });
        }
        // SEARCH ID: REQUEST_SERVICE_REJECT

        // 🛠️ BEGINNER-FRIENDLY HELPER FUNCTIONS

    }
}
