// Provider ki shift timings aur work days ke API routes.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{

    // Endpoints for managing provider working shifts and hours
    [ApiController]
    [Route("api/[controller]")]
    public partial class ShiftController : ControllerBase
    {

        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_SHIFT_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public ShiftController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_SHIFT_CONTROLLER

        // 📥 INPUT: JSON body with providerId, startTime, endTime, days, label
        // SEARCH ID: PROFILE_SHIFTS
        // Provider ke liye availability shift create karta hai.
        // Frontend: Unified Signup, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/shift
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
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: PROFILE_SHIFTS

        // 📥 INPUT: None
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_ALL
        // Shifts list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/shift
        public async Task<IActionResult> GetAll()
        {
        try
        {
            var shifts = await _context.Shifts.ToListAsync();
            return Ok(shifts);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_ALL

        // 📥 INPUT: id (shift ID)
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_BY_ID
        // Shift ID se ek shift deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/shift/{id}
        public async Task<IActionResult> GetById(int id)
        {
        try
        {
            var shift = await _context.Shifts.FirstOrDefaultAsync(s => s.ShiftId == id);
            if (shift == null)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(shift);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_GET_BY_ID

        // 📥 INPUT: providerId
        // SEARCH ID: PROFILE_LOAD
        // Provider ki shifts list karta hai.
        // Frontend: Visitor Portal, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/shift/provider/{providerId}
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProviderId(int providerId)
        {
        try
        {
            var shifts = await _context.Shifts.Where(s => s.ProviderId == providerId).ToListAsync();
            return Ok(shifts);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_LOAD

        // 📥 INPUT: id, ShiftDto JSON body
        // SEARCH ID: PROFILE_SHIFTS
        // Shift ki timing aur days update karta hai.
        // Frontend: Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/shift/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ShiftDto body)
        {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_SHIFTS

        // 📥 INPUT: id
        // SEARCH ID: PROFILE_SHIFTS
        // Shift remove karta hai.
        // Frontend: Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/shift/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
        try
        {
            var rows = await _context.Shifts.Where(s => s.ShiftId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift deleted successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_SHIFTS

        // 🛠️ HELPER: Safe time parsing
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_PARSE_TIME
        // Shift time ko TimeSpan mein parhta hai.
        // Endpoint: Backend helper.
        private static TimeSpan ParseTime(string? raw, TimeSpan fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return fallback;
            }
            if (TimeSpan.TryParse(raw, out TimeSpan ts))
            {
                return ts;
            }
            if (DateTime.TryParse(raw, out DateTime dt))
            {
                return dt.TimeOfDay;
            }
            return fallback;
        }
        // SEARCH ID: BACKEND_SHIFT_CONTROLLER_SHIFT_CONTROLLER_PARSE_TIME
    }
}
