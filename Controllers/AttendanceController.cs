// Delivery schedule, visit status, trip events aur delivery change requests ke API routes.

using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Endpoints for calendar history, today's visit workflow, and single-day skips
    [ApiController]
    [Route("api/[controller]")]
    public partial class AttendanceController : ControllerBase
    {

        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public AttendanceController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER

        // SEARCH ID: PAYMENT_MONTHLY
        // Ek subscription ke attendance records month aur year ke hisaab se deta hai.
        // Frontend: Resident Home Deliveries / Service Detail, Visitor's Resident Record Detail.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/subscription/{subscriptionId}
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
        try
        {
            var records = await GetBySubscriptionAttendance(subscriptionId, year, month);
            return Ok(records);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PAYMENT_MONTHLY

        // SEARCH ID: SERVICE_DAY_CHANGE_LIST
        // User ko uski service-day change requests deta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/adjustment-requests/user/{userId}
        [HttpGet("adjustment-requests/user/{userId}")]
        public async Task<IActionResult> GetAdjustmentRequests(int userId)
        {
        try
        {
            return Ok(await GetAdjustmentRequestsAttendance(userId));

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: SERVICE_DAY_CHANGE_LIST

        // SEARCH ID: ATTENDANCE_DELIVERY_LIST
        // Provider ki selected date ki jobs aur delivery states deta hai.
        // Frontend: Resident / Visitor Dashboard, Visitor Home.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/today/{providerId}
        [HttpGet("today/{providerId}")]
        public async Task<IActionResult> GetTodayJobs(int providerId, DateTime? date = null)
        {
        try
        {
            var jobs = await GetTodayJobsForProvider(providerId, date);
            return Ok(jobs);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST
        // Resident ki selected date ki scheduled visits aur delivery states deta hai.
        // Frontend: Resident / Visitor Dashboard, Resident Home Deliveries / Service Detail.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/resident/{residentId}
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetResidentSchedule(int residentId, DateTime? date = null)
        {
        try
        {
            var items = await GetJobsForResident(residentId, date);
            return Ok(items);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: ATTENDANCE_DELIVERY_LIST

        // SEARCH ID: ATTENDANCE_MARK_VISIT
        // Visit status aur request mein di gayi notes save karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/visit
        [HttpPost("visit")]
        public async Task<IActionResult> MarkVisit(
            int subscriptionId,
            string visitStatus = "ARRIVED",
            DateTime? visitDate = null,
            string? status = null,
            string? notes = null,
            string? markedBy = null)
        {
        try
        {
            DateTime date = visitDate ?? _context.Clock.Today;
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: ATTENDANCE_MARK_VISIT

        // SEARCH ID: ATTENDANCE_TIMEOUT
        // Attendance timeouts process karke records update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/check-timeouts
        public async Task<IActionResult> CheckTimeouts([FromQuery] int? subscriptionId = null)
        {
        try
        {
            await ProcessAttendanceTimeouts(subscriptionId);
            return Ok(new { message = "Attendance timeouts checked and updated successfully!" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: ATTENDANCE_TIMEOUT

        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ADJUST_DAY
        // Scheduled service ke ek din ka adjustment direct apply karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/adjust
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
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_ADJUST_DAY

        // SEARCH ID: SERVICE_DAY_CHANGE_REQUEST
        // Provider ko service-day modification request bhejta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/request-adjustment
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
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: SERVICE_DAY_CHANGE_REQUEST

        // SEARCH ID: SERVICE_DAY_CHANGE_RESPONSE
        // Provider ka service-day request par accept ya decline save karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/respond-adjustment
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
                {
                    return NotFound(new { message = "No adjustment request found for this date." });
                }

                return Ok(new { message = $"Adjustment response '{action}' processed successfully!" });
            }
            catch (ArgumentException ex)
            {
                return StatusCode(500, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: SERVICE_DAY_CHANGE_RESPONSE

        // SEARCH ID: DELIVERY_INSTRUCTIONS
        // Subscription ki selected visit ke delivery instructions save karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/instructions
        [HttpPost("instructions")]
        public async Task<IActionResult> SaveInstructions(
            [FromQuery] int subscriptionId,
            [FromQuery] DateTime date,
            [FromBody] System.Text.Json.JsonElement body)
        {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: DELIVERY_INSTRUCTIONS

        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_PROVIDER_WEEKDAY_TIMELINE
        // Provider ke liye weekday aur optional location par timeline banata hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/provider/{providerId}/weekday/{dayName}
        public async Task<IActionResult> GetProviderWeekdayTimeline(int providerId, string dayName, [FromQuery] double? lat = null, [FromQuery] double? lng = null)
        {
        try
        {
            var data = await GetProviderWeekdayTimelineAttendance(providerId, dayName, lat, lng);
            return Ok(data);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_PROVIDER_WEEKDAY_TIMELINE

        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_RESIDENT_WEEKDAY_SCHEDULE
        // Resident ki weekday-wise subscription schedule deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/resident/{residentId}/weekday/{dayName}
        public async Task<IActionResult> GetResidentWeekdaySchedule(int residentId, string dayName)
        {
        try
        {
            var data = await GetResidentWeekdayScheduleAttendance(residentId, dayName);
            return Ok(data);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ATTENDANCE_CONTROLLER_ATTENDANCE_CONTROLLER_GET_RESIDENT_WEEKDAY_SCHEDULE

        // SEARCH ID: ATTENDANCE_ACTIVITY
        // User aur role ke hisaab se visit activity deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/attendance/activity/{userId}
        public async Task<IActionResult> GetActivity(int userId, [FromQuery] string role = "RESIDENT")
        {
        try
        {
            var data = await GetUserActivity(userId, role);
            return Ok(data);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: ATTENDANCE_ACTIVITY

        public sealed class StartTripRequest
        {
            public string? LateReason { get; set; }
        }

        // SEARCH ID: MAP_START_TRIP
        // Aaj ki active subscription ka delivery trip start karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/start-trip
        [HttpPost("start-trip")]
        // Provider ke navigation start karne par delivery ka trip status save karta hai.
        public async Task<IActionResult> StartTrip([FromQuery] int subscriptionId, [FromBody] StartTripRequest? request = null)
        {
        try
        {
            var data = await StartTripAttendance(subscriptionId, request?.LateReason);
            if (data == null)
            {
                return BadRequest(new { message = "Subscription is not active or not scheduled for today." });
            }
            return Ok(data);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: MAP_START_TRIP

        // SEARCH ID: MAP_PROXIMITY_ALERT
        // ETA aur distance se resident ko arrival alert bhejne ka decision process karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/attendance/proximity-alert
        [HttpPost("proximity-alert")]
        // Resident ko provider ke qareeb pohanchne ki update dene ka endpoint.
        public async Task<IActionResult> ProximityAlert([FromQuery] int subscriptionId, [FromQuery] int etaMinutes = 10, [FromQuery] int distanceMeters = 200)
        {
        try
        {
            var data = await SendProximityAlert(subscriptionId, etaMinutes, distanceMeters);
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
        // SEARCH ID: MAP_PROXIMITY_ALERT

        // 📌 HELPER: Checks if a date falls within a subscription's schedule string
        // Check karta hai ke di hui date delivery schedule mein hai.
        // Endpoint: Backend helper.
        public static bool IsScheduledForDate(string? schedule, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(schedule) || schedule.Equals("Daily", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string dayName = date.ToString("dddd"); // e.g. "Tuesday"
            string shortDay = date.ToString("ddd");   // e.g. "Tue"

            var parts = schedule.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (part.Equals("Daily", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (part.Equals(dayName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (part.Equals(shortDay, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (part.Equals("Weekdays", StringComparison.OrdinalIgnoreCase) && date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                {
                    return true;
                }
                if (part.Equals("Weekends", StringComparison.OrdinalIgnoreCase) && (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday))
                {
                    return true;
                }
            }
            return false;
        }

        // 📌 HELPER: Parses time strings like "06:00:00", "07:00 AM", or "19:00" into TimeSpan
        // Visit time ko TimeSpan mein parhta hai.
        // Endpoint: Backend helper.
        public static TimeSpan? ParseSlotTime(string? timeStr)
        {
            if (string.IsNullOrWhiteSpace(timeStr))
            {
                return null;
            }
            timeStr = timeStr.Trim();
            if (TimeSpan.TryParse(timeStr, out var ts))
            {
                return ts;
            }
            if (DateTime.TryParse(timeStr, out var dt))
            {
                return dt.TimeOfDay;
            }
            return null;
        }
    }
}
