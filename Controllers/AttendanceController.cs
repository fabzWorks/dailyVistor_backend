// Delivery schedule, visit status, trip events aur delivery change requests ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: AttendanceController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 📅 ATTENDANCE CONTROLLER (/api/attendance)
    // Endpoints for calendar history, today's visit workflow, and single-day skips
    [ApiController]
    [Route("api/[controller]")]
    public partial class AttendanceController : ControllerBase
    {

        private readonly ClockReading _clock;

        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER
        private readonly AppDbContext _context;

        public AttendanceController(AppDbContext context, ClockReading clock)
        {
            _context = context;
            _clock = clock;
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER

        // 📌 WHAT THIS ENDPOINT DOES: Returns monthly attendance records for calendar view.
        // 🔗 ROUTE: GET /api/attendance/subscription/1?year=2026&month=2
        // 📥 INPUTS: subscriptionId, year (optional), month (optional).
        // 📤 RETURNS: Array of attendance dates with statuses ('PRESENT', 'ABSENT', 'OUT_OF_STATION').
        // 📱 USED IN SCREEN: Resident Record Calendar (ResidentRecordDetailView) & Provider Record Calendar (ResidentSubscriptionDetailView)
        // SEARCH ID: PAYMENT_MONTHLY
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            var records = await GetBySubscriptionAttendance(subscriptionId, year, month);
            return Ok(records);
        }
        // SEARCH ID: PAYMENT_MONTHLY

        // SEARCH ID: SERVICE_DAY_CHANGE_LIST
        [HttpGet("adjustment-requests/user/{userId}")]
        public async Task<IActionResult> GetAdjustmentRequests(int userId)
        {
            return Ok(await GetAdjustmentRequestsAttendance(userId));
        }
        // SEARCH ID: SERVICE_DAY_CHANGE_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Returns today's delivery jobs for a provider.
        // 🔗 ROUTE: GET /api/attendance/today/1?date=2026-02-27
        // 📥 INPUTS: providerId, date (optional).
        // 📤 RETURNS: Array of households to visit today on this provider's route.
        // 📱 USED IN SCREEN: Visitor Home Timeline (VisitorHomeView) & Visitor Activity Tab (VisitorActivityView)
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST
        [HttpGet("today/{providerId}")]
        public async Task<IActionResult> GetTodayJobs(int providerId, DateTime? date = null)
        {
            var jobs = await GetTodayJobsForProvider(providerId, date);
            return Ok(jobs);
        }
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Returns daily service schedule or past history for a resident.
        // 🔗 ROUTE: GET /api/attendance/resident/1?date=2026-11-13
        // 📥 INPUTS: residentId, date (optional).
        // 📤 RETURNS: Array of scheduled/delivered services with visit status, quantity, and notes.
        // 📱 USED IN SCREEN: Resident Home (ResidentHomeView), Resident Activity Tab (ResidentStatusView), Subscription Detail Calendar
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetResidentSchedule(int residentId, DateTime? date = null)
        {
            var items = await GetJobsForResident(residentId, date);
            return Ok(items);
        }
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Updates real-time visit status ("I am Arrived" / "Completed").
        // 🔗 ROUTE: POST /api/attendance/visit
        // 📥 INPUTS: subscriptionId, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), visitDate, status, notes.
        // 💾 SAVES: Updates row in Attendance table (sets status to 'PRESENT' on complete).
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Visitor Home (Start / I am Arrived / Complete Service) & Resident Home (Approve Arrival / OK - delivery received)
        // SEARCH ID: ATTENDANCE_MARK_VISIT
        [HttpPost("visit")]
        // Provider ya resident ka delivery status repository ko save karne deta hai.
        public async Task<IActionResult> MarkVisit(
            int subscriptionId,
            string visitStatus = "ARRIVED",
            DateTime? visitDate = null,
            string? status = null,
            string? notes = null,
            string? markedBy = null)
        {
            DateTime date = visitDate ?? _clock.Today;
            int result = await MarkVisitAttendance(subscriptionId, date, visitStatus, status, notes, markedBy);
            if (result == -2)
            {
                return BadRequest(new { message = "Service is not scheduled for this date according to the subscription schedule." });
            }
            if (result == -3)
            {
                return BadRequest(new { message = "Cannot mark visit before the subscription start date." });
            }
            if (result <= 0)
            {
                return BadRequest(new { message = "Subscription is not active or not found." });
            }
            return Ok(new { message = $"Visit updated to {visitStatus} successfully!" });
        }
        // SEARCH ID: ATTENDANCE_MARK_VISIT

        // 📌 WHAT THIS ENDPOINT DOES: Checks & applies 5-min resident timeout & provider missed slot timeout.
        // 🔗 ROUTE: POST /api/attendance/check-timeouts
        // 📱 USED IN SCREEN: Resident Home & Visitor Home (5-Min Confirmation Timeout & Missed-Slot Check)
        // SEARCH ID: ATTENDANCE_TIMEOUT
        [HttpPost("check-timeouts")]
        public async Task<IActionResult> CheckTimeouts([FromQuery] int? subscriptionId = null)
        {
            await ProcessAttendanceTimeouts(subscriptionId);
            return Ok(new { message = "Attendance timeouts checked and updated successfully!" });
        }
        // SEARCH ID: ATTENDANCE_TIMEOUT

        // 📌 WHAT THIS ENDPOINT DOES: Resident taps a day on calendar to change quantity or skip that day.
        // 🔗 ROUTE: POST /api/attendance/adjust
        // 📥 INPUTS: subscriptionId, date, isSkipped, quantity, notes.
        // 💾 SAVES: Updates that specific date in Attendance table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Provider Record Calendar -> Single-Day Adjustment (ResidentSubscriptionDetailView)
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ADJUST_DAY
        [HttpPost("adjust")]
        public async Task<IActionResult> AdjustDay(
            int subscriptionId,
            DateTime date,
            bool isSkipped = false,
            decimal? quantity = null,
            string? notes = null)
        {
            try
            {
                int result = await AdjustDayAttendance(subscriptionId, date, isSkipped, quantity, notes);
                if (result == -2)
                {
                    return BadRequest(new { message = "Cannot adjust day: Service is not scheduled for this date." });
                }
                if (result == -3)
                {
                    return BadRequest(new { message = "Cannot adjust date before the subscription start date." });
                }
                if (result == -4)
                {
                    return BadRequest(new { message = "Past dates cannot be changed." });
                }
                if (result <= 0)
                {
                    return BadRequest(new { message = "Subscription is not active or not found." });
                }
                return Ok(new { message = "Day schedule updated successfully!" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ADJUST_DAY

        // 📌 WHAT THIS ENDPOINT DOES: Resident sends a modification request for a day.
        // 🔗 ROUTE: POST /api/attendance/request-adjustment
        // 📱 USED IN SCREEN: Provider Record Calendar -> Request Delivery Change for a Date (ResidentSubscriptionDetailView)
        // SEARCH ID: SERVICE_DAY_CHANGE_REQUEST
        [HttpPost("request-adjustment")]
        // Resident ki quantity ya skip ki proposed change provider ke review ke liye save karta hai.
        public async Task<IActionResult> RequestAdjustment(
            int subscriptionId,
            DateTime date,
            bool isSkipped = false,
            decimal? quantity = null,
            string? notes = null)
        {
            try
            {
                await RequestAdjustmentAttendance(subscriptionId, date, isSkipped, quantity, notes);
                return Ok(new { message = "Modification request sent to provider successfully!" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: SERVICE_DAY_CHANGE_REQUEST

        // 📌 WHAT THIS ENDPOINT DOES: Provider accepts, declines, or counter-offers a modification request.
        // 🔗 ROUTE: POST /api/attendance/respond-adjustment
        // 📱 USED IN SCREEN: Resident Record Calendar -> Accept / Counter / Decline Delivery Change (ResidentRecordDetailView)
        // SEARCH ID: SERVICE_DAY_CHANGE_RESPONSE
        [HttpPost("respond-adjustment")]
        // Provider ke jawab se proposed delivery change accept ya reject karta hai.
        public async Task<IActionResult> RespondAdjustment(
            int subscriptionId,
            DateTime date,
            string action,
            decimal? counterQuantity = null,
            string? counterNotes = null)
        {
            try
            {
                int rows = await RespondAdjustmentAttendance(subscriptionId, date, action, counterQuantity, counterNotes);
                if (rows == 0)
                    return NotFound(new { message = "No adjustment request found for this date." });

                return Ok(new { message = $"Adjustment response '{action}' processed successfully!" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: SERVICE_DAY_CHANGE_RESPONSE

        // 📌 WHAT THIS ENDPOINT DOES: Resident attaches special delivery instructions for a date.
        // 🔗 ROUTE: POST /api/attendance/instructions
        // 📱 USED IN SCREEN: Resident Home Live Green Card -> Inline Instruction Box & Subscription Detail (ResidentHomeView)
        // SEARCH ID: DELIVERY_INSTRUCTIONS
        [HttpPost("instructions")]
        public async Task<IActionResult> SaveInstructions(
            [FromQuery] int subscriptionId,
            [FromQuery] DateTime date,
            [FromBody] System.Text.Json.JsonElement body)
        {
            string instructions = "";
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.TryGetProperty("instructions", out var instProp))
            {
                instructions = instProp.GetString() ?? "";
            }
            else if (body.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                instructions = body.GetString() ?? "";
            }

            int rows = await SaveInstructionsAttendance(subscriptionId, date, instructions);
            return Ok(new { message = "Instructions saved successfully!", instructions });
        }
        // SEARCH ID: DELIVERY_INSTRUCTIONS

        // 📱 USED IN SCREEN: Visitor Home Screen (VisitorHomeView — Weekday Bar & Staggered Timeline)
        // 📌 WHAT THIS ENDPOINT DOES: Returns deliveries for a selected weekday with server-computed distance & 10-min staggered times.
        // 🔗 ROUTE: GET /api/attendance/provider/{providerId}/weekday/{dayName}
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_PROVIDER_WEEKDAY_TIMELINE
        [HttpGet("provider/{providerId}/weekday/{dayName}")]
        public async Task<IActionResult> GetProviderWeekdayTimeline(int providerId, string dayName, [FromQuery] double? lat = null, [FromQuery] double? lng = null)
        {
            var data = await GetProviderWeekdayTimelineAttendance(providerId, dayName, lat, lng);
            return Ok(data);
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_PROVIDER_WEEKDAY_TIMELINE

        // 📱 USED IN SCREEN: Resident Home Screen (ResidentHomeView — Weekday Bar & Coming Services)
        // 📌 WHAT THIS ENDPOINT DOES: Returns resident's scheduled services for any selected weekday.
        // 🔗 ROUTE: GET /api/attendance/resident/{residentId}/weekday/{dayName}
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_RESIDENT_WEEKDAY_SCHEDULE
        [HttpGet("resident/{residentId}/weekday/{dayName}")]
        public async Task<IActionResult> GetResidentWeekdaySchedule(int residentId, string dayName)
        {
            var data = await GetResidentWeekdayScheduleAttendance(residentId, dayName);
            return Ok(data);
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_RESIDENT_WEEKDAY_SCHEDULE

        // 📱 USED IN SCREEN: Visitor Activity Tab (VisitorActivityView) & Resident Activity Tab (ResidentStatusView)
        // 📌 WHAT THIS ENDPOINT DOES: Returns server-categorized Pending, Completed, and Delayed deliveries for today.
        // 🔗 ROUTE: GET /api/attendance/activity/{userId}?role=PROVIDER
        // SEARCH ID: ATTENDANCE_ACTIVITY
        [HttpGet("activity/{userId}")]
        public async Task<IActionResult> GetActivity(int userId, [FromQuery] string role = "RESIDENT")
        {
            var data = await GetUserActivity(userId, role);
            return Ok(data);
        }
        // SEARCH ID: ATTENDANCE_ACTIVITY

        // 📱 USED IN SCREEN: Visitor Home Screen (VisitorHomeView — Start Work / Navigate) & Visitor Map Screen (VisitorMapView)
        // 📌 WHAT THIS ENDPOINT DOES: Marks delivery trip as NAVIGATING (On the Way) and notifies resident.
        // 🔗 ROUTE: POST /api/attendance/start-trip?subscriptionId=1
        // SEARCH ID: MAP_START_TRIP
        [HttpPost("start-trip")]
        // Provider ke navigation start karne par delivery ka trip status save karta hai.
        public async Task<IActionResult> StartTrip([FromQuery] int subscriptionId)
        {
            var data = await StartTripAttendance(subscriptionId);
            if (data == null) return BadRequest(new { message = "Subscription is not active or not scheduled for today." });
            return Ok(data);
        }
        // SEARCH ID: MAP_START_TRIP

        // 📱 USED IN SCREEN: Visitor Map Screen (VisitorMapView — Auto 10-Min Proximity Alert)
        // 📌 WHAT THIS ENDPOINT DOES: Sends proximity notification from server when provider is <= 10 min away.
        // 🔗 ROUTE: POST /api/attendance/proximity-alert?subscriptionId=1&etaMinutes=9&distanceMeters=400
        // SEARCH ID: MAP_PROXIMITY_ALERT
        [HttpPost("proximity-alert")]
        // Resident ko provider ke qareeb pohanchne ki update dene ka endpoint.
        public async Task<IActionResult> ProximityAlert([FromQuery] int subscriptionId, [FromQuery] int etaMinutes = 10, [FromQuery] int distanceMeters = 200)
        {
            var data = await SendProximityAlert(subscriptionId, etaMinutes, distanceMeters);
            if (data == null) return NotFound(new { message = "Subscription not found." });
            return Ok(data);
        }
        // SEARCH ID: MAP_PROXIMITY_ALERT

        // 📌 HELPER: Checks if a date falls within a subscription's schedule string
        // 📱 USED IN SCREEN: AttendanceController Backend Logic
        public static bool IsScheduledForDate(string? schedule, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(schedule) || schedule.Equals("Daily", StringComparison.OrdinalIgnoreCase))
                return true;

            string dayName = date.ToString("dddd"); // e.g. "Tuesday"
            string shortDay = date.ToString("ddd");   // e.g. "Tue"

            var parts = schedule.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (part.Equals("Daily", StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals(dayName, StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals(shortDay, StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals("Weekdays", StringComparison.OrdinalIgnoreCase) && date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) return true;
                if (part.Equals("Weekends", StringComparison.OrdinalIgnoreCase) && (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)) return true;
            }
            return false;
        }

        // 📌 HELPER: Parses time strings like "06:00:00", "07:00 AM", or "19:00" into TimeSpan
        // 📱 USED IN SCREEN: AttendanceController Backend Logic
        public static TimeSpan? ParseSlotTime(string? timeStr)
        {
            if (string.IsNullOrWhiteSpace(timeStr)) return null;
            timeStr = timeStr.Trim();
            if (TimeSpan.TryParse(timeStr, out var ts)) return ts;
            if (DateTime.TryParse(timeStr, out var dt)) return dt.TimeOfDay;
            return null;
        }
    }
}
