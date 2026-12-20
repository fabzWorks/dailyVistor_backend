// Provider ki shift timings aur work days ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: ShiftController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{

    // ⏰ SHIFT CONTROLLER (/api/shift)
    // Endpoints for managing provider working shifts and hours
    [ApiController]
    [Route("api/[controller]")]
    public partial class ShiftController : ControllerBase
    {

        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_SHIFT_CONTROLLER
        private readonly AppDbContext _context;

        public ShiftController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_SHIFT_CONTROLLER

        // 📌 ENDPOINT 1: Create a new shift
        // 🔗 ROUTE: POST /api/shift
        // 📥 INPUT: JSON body with providerId, startTime, endTime, days, label
        // 💾 DATABASE: INSERT into Shift table
        // 📤 OUTPUT: 201 Created with shiftId
        // 📱 USED IN SCREEN: Visitor Profile -> Edit Service Availability Shifts
        // SEARCH ID: PROFILE_SHIFTS
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ShiftDto body)
        {
            try
            {
                TimeSpan startTs = ParseTime(body.StartTime, new TimeSpan(7, 0, 0));
                TimeSpan endTs = ParseTime(body.EndTime, new TimeSpan(11, 0, 0));

                var shift = new Shift
                {
                    ProviderId = body.ProviderId,
                    StartTime = startTs,
                    EndTime = endTs,
                    Days = body.Days,
                    Label = body.Label
                };
                _context.Shifts.Add(shift);
                await _context.SaveChangesAsync();
                int shiftId = shift.ShiftId;
                return CreatedAtAction(nameof(GetById), new { id = shiftId }, new { message = "Shift created", shiftId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: PROFILE_SHIFTS

        // 📌 ENDPOINT 2: Get all shifts
        // 🔗 ROUTE: GET /api/shift
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM Shift
        // 📤 OUTPUT: List of all shifts
        // 📱 USED IN SCREEN: Provider Shift Schedule Listing
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_ALL
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var shifts = await _context.Shifts.ToListAsync();
            return Ok(shifts);
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_ALL

        // 📌 ENDPOINT 3: Get 1 shift by ID
        // 🔗 ROUTE: GET /api/shift/{id}
        // 📥 INPUT: id (shift ID)
        // 💾 DATABASE: SELECT FROM Shift WHERE shift_id = @id
        // 📤 OUTPUT: Shift object or 404
        // 📱 USED IN SCREEN: Provider Shift Detail Lookup
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_BY_ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var shift = await _context.Shifts.FirstOrDefaultAsync(s => s.ShiftId == id);
            if (shift == null)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(shift);
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_BY_ID

        // 📌 ENDPOINT 4: Get shifts for a specific provider
        // 🔗 ROUTE: GET /api/shift/provider/{providerId}
        // 📥 INPUT: providerId
        // 💾 DATABASE: SELECT FROM Shift WHERE provider_id = @providerId
        // 📤 OUTPUT: List of shifts for that provider
        // 📱 USED IN SCREEN: Visitor Profile -> Edit Service & Provider Availability Check (RequestServiceView)
        // SEARCH ID: PROFILE_LOAD
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProviderId(int providerId)
        {
            var shifts = await _context.Shifts.Where(s => s.ProviderId == providerId).ToListAsync();
            return Ok(shifts);
        }
        // SEARCH ID: PROFILE_LOAD

        // 📌 ENDPOINT 5: Update a shift
        // 🔗 ROUTE: PUT /api/shift/{id}
        // 📥 INPUT: id, ShiftDto JSON body
        // 💾 DATABASE: UPDATE Shift
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Visitor Profile -> Update Availability Shift
        // SEARCH ID: PROFILE_SHIFTS
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ShiftDto body)
        {
            TimeSpan startTs = ParseTime(body.StartTime, new TimeSpan(7, 0, 0));
            TimeSpan endTs = ParseTime(body.EndTime, new TimeSpan(11, 0, 0));

            var rows = await _context.Shifts.Where(s => s.ShiftId == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.ProviderId, body.ProviderId)
                    .SetProperty(s => s.StartTime, startTs)
                    .SetProperty(s => s.EndTime, endTs)
                    .SetProperty(s => s.Days, body.Days)
                    .SetProperty(s => s.Label, body.Label));
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift updated successfully" });
        }
        // SEARCH ID: PROFILE_SHIFTS

        // 📌 ENDPOINT 6: Delete a shift
        // 🔗 ROUTE: DELETE /api/shift/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM Shift WHERE shift_id = @id
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Visitor Profile -> Delete Availability Shift
        // SEARCH ID: PROFILE_SHIFTS
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _context.Shifts.Where(s => s.ShiftId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift deleted successfully" });
        }
        // SEARCH ID: PROFILE_SHIFTS

        // 🛠️ HELPER: Safe time parsing
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_PARSE_TIME
        private static TimeSpan ParseTime(string? raw, TimeSpan fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            if (TimeSpan.TryParse(raw, out TimeSpan ts)) return ts;
            if (DateTime.TryParse(raw, out DateTime dt)) return dt.TimeOfDay;
            return fallback;
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_PARSE_TIME
    }
}
