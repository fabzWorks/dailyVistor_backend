// Database mein service ka naam create, read, update aur delete karne ke API routes.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Ye controller /api/service par aane wali requests sambhalta hai.
    [ApiController]
    [Route("api/[controller]")]
    public partial class ServiceController : ControllerBase
    {

        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_SERVICE_CONTROLLER
        private readonly AppDbContext _context;

        public ServiceController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_SERVICE_CONTROLLER

        // SEARCH ID: CATALOG_SERVICE_LIST
        [HttpPost]
        public async Task<IActionResult> Create(string service)
        {
            if (string.IsNullOrWhiteSpace(service))
            {
                return BadRequest(new { message = "Service name cannot be empty" });
            }

            var item = new ServiceItem { Service = service };
            _context.Services.Add(item);
            await _context.SaveChangesAsync();
            int id = item.ServiceId;
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "Service created", serviceId = id });
        }
        // SEARCH ID: CATALOG_SERVICE_LIST

        // GET /api/service. Website ki service list yahan se aati hai.
        // SEARCH ID: CATALOG_SERVICE_LIST
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var services = await _context.Services.OrderBy(s => s.Service).ToListAsync();
            return Ok(services);
        }
        // SEARCH ID: CATALOG_SERVICE_LIST

        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_GET_BY_ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == id);
            if (service == null)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(service);
        }
        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_GET_BY_ID

        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_UPDATE
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string service)
        {
            var rows = await _context.Services.Where(s => s.ServiceId == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Service, service));
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service updated successfully" });
        }
        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_UPDATE

        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_DELETE
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _context.Services.Where(s => s.ServiceId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service deleted successfully" });
        }
        // SEARCH ID: BACKEND_SERVICE_CONTROLLER_SERVICE_CONTROLLER_DELETE
    }
}
