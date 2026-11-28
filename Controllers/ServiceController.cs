using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceController : ControllerBase
    {
        private readonly ServiceRepository _serviceRepo;

        public ServiceController(ServiceRepository serviceRepo)
        {
            _serviceRepo = serviceRepo;
        }

        [HttpPost]
        public async Task<IActionResult> Create(string service)
        {
            if (string.IsNullOrWhiteSpace(service))
            {
                return BadRequest(new { message = "Service name cannot be empty" });
            }

            int id = await _serviceRepo.Create(service);
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "Service created", serviceId = id });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var services = await _serviceRepo.GetAll();
            return Ok(services);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var service = await _serviceRepo.GetById(id);
            if (service == null)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(service);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string service)
        {
            var rows = await _serviceRepo.Update(id, service);
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service updated successfully" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _serviceRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service deleted successfully" });
        }
    }
}
