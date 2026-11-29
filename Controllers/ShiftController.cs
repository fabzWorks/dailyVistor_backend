using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /shift  -  provider kin dinon aur kis time kaam karta hai
    [ApiController]
    [Route("api/my/shift")]
    [Route("api/shift")]
    public class ShiftController : ControllerBase
    {
        private readonly AppDbContext db;

        public ShiftController(AppDbContext context)
        {
            db = context;
        }

        // POST /shift?providerId=1&startTime=06:00&endTime=10:00&days=Mon,Tue&label=Morning
        [HttpPost]
        public IActionResult Create(int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            // din ke bina shift kisi request se match nahi ho sakti, isliye days zaroori hain
            if (string.IsNullOrWhiteSpace(days))
            {
                return BadRequest(new { message = "Select at least one service day for the shift." });
            }

            try
            {
                var shift = new ShiftEntity
                {
                    ProviderId = providerId,
                    StartTime = startTime,
                    EndTime = endTime,
                    Days = days,
                    Label = label
                };

                db.Shifts.Add(shift);
                db.SaveChanges();

                int shiftId = shift.ShiftId;
                return CreatedAtAction(nameof(GetById), new { id = shiftId }, new { message = "Shift created", shiftId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /shift
        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                var shifts = db.Shifts
                    .OrderBy(s => s.ShiftId)
                    .Select(s => new
                    {
                        s.ShiftId,
                        s.ProviderId,
                        s.StartTime,
                        s.EndTime,
                        s.Days,
                        s.Label
                    })
                    .ToList();

                return Ok(shifts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /shift/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var shift = db.Shifts
                    .Where(s => s.ShiftId == id)
                    .Select(s => new
                    {
                        s.ShiftId,
                        s.ProviderId,
                        s.StartTime,
                        s.EndTime,
                        s.Days,
                        s.Label
                    })
                    .FirstOrDefault();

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

        // GET /shift/provider/1   -> ek provider ki saari shifts
        [HttpGet("provider/{providerId}")]
        public IActionResult GetByProviderId(int providerId)
        {
            try
            {
                var shifts = db.Shifts
                    .Where(s => s.ProviderId == providerId)
                    .Select(s => new
                    {
                        s.ShiftId,
                        s.ProviderId,
                        s.StartTime,
                        s.EndTime,
                        s.Days,
                        s.Label
                    })
                    .ToList();

                return Ok(shifts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /shift/1?providerId=1&startTime=...&endTime=...&days=...&label=...
        [HttpPut("{id}")]
        public IActionResult Update(int id, int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(days))
            {
                return BadRequest(new { message = "Select at least one service day for the shift." });
            }

            try
            {
                var shift = db.Shifts
                    .Where(s => s.ShiftId == id)
                    .FirstOrDefault();

                if (shift == null)
                {
                    return NotFound(new { message = $"Shift with ID {id} not found" });
                }

                shift.ProviderId = providerId;
                shift.StartTime = startTime;
                shift.EndTime = endTime;
                shift.Days = days;
                shift.Label = label;
                db.SaveChanges();

                return Ok(new { message = "Shift updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /shift/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var shift = db.Shifts
                    .Where(s => s.ShiftId == id)
                    .FirstOrDefault();

                if (shift == null)
                {
                    return NotFound(new { message = $"Shift with ID {id} not found" });
                }

                db.Shifts.Remove(shift);
                db.SaveChanges();

                return Ok(new { message = "Shift deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

    }
}

