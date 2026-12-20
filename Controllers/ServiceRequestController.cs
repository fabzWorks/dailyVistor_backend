// =====================================================
// FILE: ServiceRequestController.cs
// PURPOSE: Selected provider aur request groups ko save karo taake Visitor pending request dekh sake. Resident ya Visitor ki ID se requests parho aur cards ke liye arrange karo. Pending request decline karo aur frontend par naya status dikhao.
// SCREEN / FEATURE: Send service request, Service request list, Reject service request
// PARENT / CALLER: Program.cs aur ASP.NET route dispatch
// RELATED FRONTEND: RequestService.jsx, RequestSent.jsx, residentService.js, useVisitorData.js, communityService.js, AppState.jsx
// BACKEND CONTROLLER: ServiceRequestController.cs
// BACKEND REPOSITORY: —
// DATABASE TABLES: ServiceProvider, Service, ServiceRequest, User, Notification, Address
// API ENDPOINTS: POST /api/servicerequest, POST /api/servicerequest/create, POST /api/residents/service-request, GET /api/servicerequest/provider/{providerId}, GET /api/servicerequest/resident/{residentId}, POST /api/servicerequest/{requestId}/reject, GET /api/servicerequest/resident/{id}, GET /api/servicerequest/provider/{id}, POST /api/servicerequest/{id}/reject
// FUNCTIONALITIES: ServiceRequestController, CreateServiceRequest, GetByProvider, GetByResident, RejectRequest
// COMMON CHANGES: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
// OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
// =====================================================

// Service booking requests create karta hai aur resident aur provider ki lists deta hai.

// =============================================================================
// 🎓 BEGINNER GUIDE — CONTROLLER: ServiceRequestController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.
// =============================================================================

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using fyp2.Data;
using System.Text.Json;
using System.Globalization;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🤝 SERVICE REQUEST CONTROLLER (/api/servicerequest)
    // Handles the flow of:
    // 1. Resident sending a service request to a provider (Milkman, Newspaper, etc.)
    // 2. Provider viewing pending requests
    // 3. Provider accepting request -> creates active Subscription
    // 4. Provider rejecting request -> notifies resident
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public partial class ServiceRequestController : ControllerBase
    {

        private readonly ClockReading _clock;

        // =====================================================
        // START TASK: SERVICE REQUEST CONTROLLER
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER
        // =====================================================
        // PURPOSE: Service Request Controller ka application qadam chalana.
        // DATA SOURCE: Program.cs ki dependency injection yahan (ClockReading clock) deti hai. Instance field mein reference store hota hai.
        // WORKING: Injected dependency ko field mein rakho taake request ke methods wahi connection factory, repository ya clock use kar saken.
        // RELATED FILES: —.
        // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
        // =====================================================
        private readonly AppDbContext _context;

        public ServiceRequestController(AppDbContext context, ClockReading clock)
        {
            _clock = clock;
            _context = context;
        }
        // =====================================================
        // END TASK: SERVICE REQUEST CONTROLLER
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER
        // =====================================================

        // ========================================================================
        // 📌 ENDPOINT 1: Resident sends a service request to a provider
        // 🔗 ROUTES: POST /api/servicerequest  OR  POST /api/residents/service-request
        // ========================================================================
        // 📱 USED IN SCREEN: New Subscription -> Step 3 Confirm & Send Request (RequestServiceView)
        // =====================================================
        // START TASK: SEND SERVICE REQUEST / CREATE SERVICE REQUEST
        // SEARCH ID: REQUEST_SERVICE_SEND
        // =====================================================
        // PURPOSE: Selected provider aur request groups ko save karo taake Visitor pending request dekh sake.
        // DATA SOURCE: POST /api/servicerequest, POST /api/servicerequest/create, POST /api/residents/service-request → ([FromBody] JsonElement body). FromBody JSON body se value bind karta hai.
        // RELATED FILES: RequestService.jsx → RequestService, RequestService.jsx → formSnapshot, RequestService.jsx → sendBooking, RequestSent.jsx → RequestSent, residentService.js → createServiceRequest.
        // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
        // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
        // DATABASE: ServiceProvider, Service, ServiceRequest, User, Notification.
        // =====================================================
        [HttpPost]
        [HttpPost("create")]
        [HttpPost("/api/residents/service-request")]
        public async Task<IActionResult> CreateServiceRequest([FromBody] JsonElement body)
        {
            // -------------------------------------------------------------
            // STEP 1: READ INPUT PARAMETERS SAFELY FROM JSON BODY
            // -------------------------------------------------------------
            int residentId = ReadInt(body, "residentId", "ResidentId");
            int providerId = ReadInt(body, "providerId", "ProviderId");
            string serviceType = ReadString(body, "serviceType", "ServiceType");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {

                // -------------------------------------------------------------
                // STEP 2: FIND EXACT PROVIDER ID (CHECK provider_id FIRST, FALLBACK TO user_id ONLY IF NOT FOUND)
                // -------------------------------------------------------------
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

                // -------------------------------------------------------------
                // STEP 3: FIND SERVICE ID (FROM PROVIDER OR SERVICE NAME)
                // -------------------------------------------------------------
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

                // -------------------------------------------------------------
                // STEP 4: PARSE START DATE, DAYS, AND DELIVERY TIME WINDOW
                // -------------------------------------------------------------
                string startDate = ReadDate(body, "startDate", "StartDate");
                string selectedDays = ReadDaysList(body, "selectedDays", "SelectedDays");
                string fromTime = NormalizeTimeTo24Hour(ReadString(body, "fromTime", "FromTime"), "06:00:00");
                string toTime = NormalizeTimeTo24Hour(ReadString(body, "toTime", "ToTime"), "11:00:00");
                string notes = ReadString(body, "notes", "Notes");
                string? safeNotes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 500 ? notes.Substring(0, 500) : notes);

                // -------------------------------------------------------------
                // STEP 5: SAVE TO DATABASE (TABLE: ServiceRequest)
                // -------------------------------------------------------------
                // =====================================================
                // START TASK: REQUEST SERVICE DATABASE INSERT
                // SEARCH ID: REQUEST_SERVICE_DATABASE_INSERT
                // RELATED SEARCH ID: REQUEST_SERVICE_SEND
                // =====================================================
                // PURPOSE: REQUEST SERVICE DATABASE INSERT ka backend qadam trace karna.
                // DATA SOURCE: Parsed resident/provider/service IDs aur requested booking details.
                // WORKING: INSERT selected time aur days ke sath request row save karta hai. Returned ID se frontend pending request ko identify karta hai.
                // RELATED FILES: ServiceRequestController.cs → CreateServiceRequest. Complete caller flow ke liye REQUEST_SERVICE_SEND search karo.
                // MODIFICATION GUIDE: Nayi request field ke liye residentService.js, controller bindings aur INSERT column/value order check karo.
                // =====================================================
                var request = new ServiceRequest
                {
                    ResidentId = residentId,
                    ProviderId = providerId,
                    ServiceId = serviceId,
                    StartDate = DateTime.ParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    SelectedDays = selectedDays,
                    FromTime = TimeSpan.Parse(fromTime, CultureInfo.InvariantCulture),
                    ToTime = TimeSpan.Parse(toTime, CultureInfo.InvariantCulture),
                    Status = "PENDING",
                    Notes = safeNotes
                };
                _context.ServiceRequests.Add(request);
                await _context.SaveChangesAsync();
                int requestId = request.RequestId;

                // -------------------------------------------------------------
                // STEP 6: SEND IN-APP NOTIFICATION TO THE PROVIDER
                // -------------------------------------------------------------
                try
                {
                    int? provUserId = await _context.ServiceProviders
                        .Where(row => row.ProviderId == providerId)
                        .Select(row => (int?)row.UserId)
                        .FirstOrDefaultAsync();
                    if (provUserId.HasValue)
                    {
                        string resName = await _context.Users
                            .Where(row => row.UserId == residentId)
                            .Select(row => row.UserName)
                            .FirstOrDefaultAsync() ?? "Resident";

                        var notification = new Notification

                        {

                            UserId = provUserId.Value,

                            Title = "New Service Request",

                            Message = $"{resName} sent a subscription request starting on {startDate}.",

                            Type = "REQUEST"

                        };

                        _context.Notifications.Add(notification);

                        await _context.SaveChangesAsync();
                    }
                }
                catch { }

                // -------------------------------------------------------------
                // STEP 7: RETURN SUCCESS RESPONSE
                // -------------------------------------------------------------
                return StatusCode(201, new
                {
                    message = "Service request sent successfully",
                    requestId = requestId,
                    status = "PENDING"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Service request failed: " + ex.Message });
            }
        }
        // =====================================================
        // END TASK: SEND SERVICE REQUEST / CREATE SERVICE REQUEST
        // SEARCH ID: REQUEST_SERVICE_SEND
        // =====================================================

        // ========================================================================
        // 📌 ENDPOINT 2: Provider views requests sent to them
        // 🔗 ROUTE: GET /api/servicerequest/provider/1
        // ========================================================================
        // 📱 USED IN SCREEN: Visitor Schedule -> Incoming Requests (VisitorScheduleView) & Visitor Home Pending Count
        // =====================================================
        // START TASK: SERVICE REQUEST LIST / GET BY PROVIDER
        // SEARCH ID: REQUEST_SERVICE_LIST
        // =====================================================
        // PURPOSE: Resident ya Visitor ki ID se requests parho aur cards ke liye arrange karo.
        // DATA SOURCE: GET /api/servicerequest/provider/{providerId} → (int providerId). ASP.NET route/query ya complex model ki inferred binding use karta hai.
        // RELATED FILES: useVisitorData.js → useVisitorRequests, useVisitorData.js → useEffect, communityService.js → getResidentRequests, communityService.js → getProviderRequests.
        // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
        // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
        // DATABASE: ServiceRequest, User, Address, Service, ServiceProvider.
        // =====================================================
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
                    try { if (address.area != null) resArea = (string)address.area; } catch {}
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
        // =====================================================
        // END TASK: SERVICE REQUEST LIST / GET BY PROVIDER
        // SEARCH ID: REQUEST_SERVICE_LIST
        // =====================================================

        // ========================================================================
        // 📌 ENDPOINT 3: Resident views their own sent requests
        // 🔗 ROUTE: GET /api/servicerequest/resident/1
        // ========================================================================
        // 📱 USED IN SCREEN: Resident Schedule -> Pending Requests (ResidentScheduleView)
        // =====================================================
        // START TASK: SERVICE REQUEST LIST / GET BY RESIDENT
        // SEARCH ID: REQUEST_SERVICE_LIST
        // =====================================================
        // PURPOSE: Resident ya Visitor ki ID se requests parho aur cards ke liye arrange karo.
        // DATA SOURCE: GET /api/servicerequest/resident/{residentId} → (int residentId). ASP.NET route/query ya complex model ki inferred binding use karta hai.
        // RELATED FILES: useVisitorData.js → useVisitorRequests, useVisitorData.js → useEffect, communityService.js → getResidentRequests, communityService.js → getProviderRequests.
        // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
        // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
        // DATABASE: ServiceRequest, ServiceProvider, User, Service, Address.
        // =====================================================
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
        // =====================================================
        // END TASK: SERVICE REQUEST LIST / GET BY RESIDENT
        // SEARCH ID: REQUEST_SERVICE_LIST
        // =====================================================

        // ========================================================================
        // 📌 ENDPOINT 5: Provider rejects request
        // 🔗 ROUTE: POST /api/servicerequest/{requestId}/reject
        // ========================================================================
        // 📱 USED IN SCREEN: Visitor Schedule -> Decline Incoming Service Request (VisitorScheduleView)
        // =====================================================
        // START TASK: REJECT SERVICE REQUEST / REJECT REQUEST
        // SEARCH ID: REQUEST_SERVICE_REJECT
        // =====================================================
        // PURPOSE: Pending request decline karo aur frontend par naya status dikhao.
        // DATA SOURCE: POST /api/servicerequest/{requestId}/reject → (int requestId). ASP.NET route/query ya complex model ki inferred binding use karta hai.
        // RELATED FILES: AppState.jsx → AppStateProvider, AppState.jsx → rejectServiceRequest, communityService.js → rejectRequest.
        // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
        // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
        // DATABASE: ServiceRequest, Service, ServiceProvider, User, Notification.
        // =====================================================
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
            if (req == null) return NotFound(new { message = "Service request not found." });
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

            return Ok(new { message = "Request rejected." });
        }
        // =====================================================
        // END TASK: REJECT SERVICE REQUEST / REJECT REQUEST
        // SEARCH ID: REQUEST_SERVICE_REJECT
        // =====================================================

        // ========================================================================
        // 🛠️ BEGINNER-FRIENDLY HELPER FUNCTIONS
        // ========================================================================

    }
}
