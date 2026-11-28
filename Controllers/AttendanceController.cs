using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📅 ATTENDANCE CONTROLLER (/api/attendance)
    // Endpoints for calendar history, today's visit workflow, and single-day skips
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class AttendanceController : ControllerBase
    {
        private readonly AttendanceRepository _attRepo;

        public AttendanceController(AttendanceRepository attRepo)
        {
            _attRepo = attRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns monthly attendance records for calendar view.
        // 🔗 ROUTE: GET /api/attendance/subscription/1?year=2026&month=2
        // 📥 INPUTS: subscriptionId, year (optional), month (optional).
        // 📤 RETURNS: Array of attendance dates with statuses ('PRESENT', 'ABSENT', 'OUT_OF_STATION').
        // ========================================================================
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            var records = await _attRepo.GetBySubscription(subscriptionId, year, month);
            return Ok(records);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns today's delivery jobs for a provider.
        // 🔗 ROUTE: GET /api/attendance/today/1?date=2026-02-27
        // 📥 INPUTS: providerId, date (optional).
        // 📤 RETURNS: Array of households to visit today on this provider's route.
        // ========================================================================
        [HttpGet("today/{providerId}")]
        public async Task<IActionResult> GetTodayJobs(int providerId, DateTime? date = null)
        {
            var jobs = await _attRepo.GetTodayJobsForProvider(providerId, date);
            return Ok(jobs);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns daily service schedule or past history for a resident.
        // 🔗 ROUTE: GET /api/attendance/resident/1?date=2026-11-13
        // 📥 INPUTS: residentId, date (optional).
        // 📤 RETURNS: Array of scheduled/delivered services with visit status, quantity, and notes.
        // ========================================================================
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetResidentSchedule(int residentId, DateTime? date = null)
        {
            var items = await _attRepo.GetJobsForResident(residentId, date);
            return Ok(items);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Updates real-time visit status ("I am Arrived" / "Completed").
        // 🔗 ROUTE: POST /api/attendance/visit
        // 📥 INPUTS: subscriptionId, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), visitDate, status, notes.
        // 💾 SAVES: Updates row in Attendance table (sets status to 'PRESENT' on complete).
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("visit")]
        public async Task<IActionResult> MarkVisit(
            int subscriptionId, 
            string visitStatus = "ARRIVED", 
            DateTime? visitDate = null, 
            string? status = null, 
            string? notes = null)
        {
            DateTime date = visitDate ?? DateTime.Today;
            await _attRepo.MarkVisit(subscriptionId, date, visitStatus, status, notes);
            try { await _attRepo.NotifyVisitChange(subscriptionId, visitStatus); } catch { /* a failed notification must never fail the visit update */ }
            return Ok(new { message = $"Visit updated to {visitStatus} successfully!" });
        }


        // Visitor tapped Navigate -> POST /api/attendance/trip/start?subscriptionId=1
        [HttpPost("trip/start")]
        public async Task<IActionResult> StartTrip(int subscriptionId, DateTime? date = null)
        {
            await _attRepo.StartTrip(subscriptionId, date ?? DateTime.Today);
            return Ok(new { message = "Trip started" });
        }

        // Visitor is 10 min (or less) away -> POST /api/attendance/trip/near?subscriptionId=1&etaMinutes=9
        [HttpPost("trip/near")]
        public async Task<IActionResult> TripNear(int subscriptionId, int etaMinutes = 10, DateTime? date = null)
        {
            bool sent = await _attRepo.MarkNear(subscriptionId, date ?? DateTime.Today, etaMinutes);
            return Ok(new { sent, message = sent ? "Resident notified" : "Resident was already notified" });
        }

        // Resident instruction for the visitor -> PUT /api/attendance/note?subscriptionId=1&note=Leave at gate
        [HttpPut("note")]
        public async Task<IActionResult> SaveNote(int subscriptionId, string? note = null, DateTime? date = null)
        {
            await _attRepo.SaveResidentNote(subscriptionId, date ?? DateTime.Today, note);
            return Ok(new { message = "Instruction saved" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident taps a day on calendar to change quantity or skip that day.
        // 🔗 ROUTE: POST /api/attendance/adjust
        // 📥 INPUTS: subscriptionId, date, isSkipped, quantity, notes.
        // 💾 SAVES: Updates that specific date in Attendance table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("adjust")]
        public async Task<IActionResult> AdjustDay(
            int subscriptionId, 
            DateTime date, 
            bool isSkipped = false, 
            decimal? quantity = null, 
            string? notes = null)
        {
            await _attRepo.AdjustDay(subscriptionId, date, isSkipped, quantity, notes);
            return Ok(new { message = "Day schedule updated successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident sends a modification request for a day.
        // 🔗 ROUTE: POST /api/attendance/request-adjustment
        // ========================================================================
        [HttpPost("request-adjustment")]
        public async Task<IActionResult> RequestAdjustment(
            int subscriptionId, 
            DateTime date, 
            bool isSkipped = false, 
            decimal? quantity = null, 
            string? notes = null)
        {
            await _attRepo.RequestAdjustment(subscriptionId, date, isSkipped, quantity, notes);
            return Ok(new { message = "Modification request sent to provider successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Provider accepts, declines, or counter-offers a modification request.
        // 🔗 ROUTE: POST /api/attendance/respond-adjustment
        // ========================================================================
        [HttpPost("respond-adjustment")]
        public async Task<IActionResult> RespondAdjustment(
            int subscriptionId, 
            DateTime date, 
            string action, 
            decimal? counterQuantity = null, 
            string? counterNotes = null)
        {
            await _attRepo.RespondAdjustment(subscriptionId, date, action, counterQuantity, counterNotes);
            return Ok(new { message = $"Adjustment response '{action}' processed successfully!" });
        }
    }
}
