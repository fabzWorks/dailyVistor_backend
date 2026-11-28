using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShiftController : ControllerBase
    {
        private readonly ShiftRepository _shiftRepo;

        public ShiftController(ShiftRepository shiftRepo)
        {
            _shiftRepo = shiftRepo;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            // a shift without days can never match a resident's request, so days are required
            if (string.IsNullOrWhiteSpace(days))
            {
                return BadRequest(new { message = "Select at least one service day for the shift." });
            }
            try
            {
                int shiftId = await _shiftRepo.Create(providerId, startTime, endTime, days, label);
                return CreatedAtAction(nameof(GetById), new { id = shiftId }, new { message = "Shift created", shiftId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var shifts = await _shiftRepo.GetAll();
            return Ok(shifts);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var shift = await _shiftRepo.GetById(id);
            if (shift == null)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(shift);
        }

        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProviderId(int providerId)
        {
            var shifts = await _shiftRepo.GetByProviderId(providerId);
            return Ok(shifts);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(days))
            {
                return BadRequest(new { message = "Select at least one service day for the shift." });
            }
            var rows = await _shiftRepo.Update(id, providerId, startTime, endTime, days, label);
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift updated successfully" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _shiftRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift deleted successfully" });
        }
    }
}
