using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /service  -  services ki list (Milk, Garbage, Newspaper...)
    [ApiController]
    [Route("api/my/service")]
    [Route("api/service")]
    public class ServiceController : ControllerBase
    {
        private readonly AppDbContext db;

        public ServiceController(AppDbContext context)
        {
            db = context;
        }

        // POST /service?service=Milk
        [HttpPost]
        public IActionResult Create(string service)
        {
            if (string.IsNullOrWhiteSpace(service))
            {
                return BadRequest(new { message = "Service name cannot be empty" });
            }

            try
            {
                var newService = new ServiceEntity { ServiceName = service };
                db.Services.Add(newService);
                db.SaveChanges();

                int id = newService.ServiceId;   // database ne jo naya id diya
                return CreatedAtAction(nameof(GetById), new { id }, new { message = "Service created", serviceId = id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /service
        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                var services = db.Services
                    .OrderBy(s => s.ServiceName)
                    .Select(s => new
                    {
                        s.ServiceId,
                        Service = s.ServiceName
                    })
                    .ToList();

                return Ok(services);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /service/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var service = db.Services
                    .Where(s => s.ServiceId == id)
                    .Select(s => new
                    {
                        s.ServiceId,
                        Service = s.ServiceName
                    })
                    .FirstOrDefault();

                if (service == null)
                {
                    return NotFound(new { message = $"Service with ID {id} not found" });
                }

                return Ok(service);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /service/1?service=Milk
        [HttpPut("{id}")]
        public IActionResult Update(int id, string service)
        {
            try
            {
                var existing = db.Services
                    .Where(s => s.ServiceId == id)
                    .FirstOrDefault();

                if (existing == null)
                {
                    return NotFound(new { message = $"Service with ID {id} not found" });
                }

                existing.ServiceName = service;
                db.SaveChanges();

                return Ok(new { message = "Service updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /service/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var existing = db.Services
                    .Where(s => s.ServiceId == id)
                    .FirstOrDefault();

                if (existing == null)
                {
                    return NotFound(new { message = $"Service with ID {id} not found" });
                }

                db.Services.Remove(existing);
                db.SaveChanges();

                return Ok(new { message = "Service deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

    }
}

