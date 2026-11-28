using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AddressController : ControllerBase
    {
        private readonly AddressRepository _addressRepo;

        public AddressController(AddressRepository addressRepo)
        {
            _addressRepo = addressRepo;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                int addressId = await _addressRepo.Create(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
                return CreatedAtAction(nameof(GetById), new { id = addressId }, new { message = "Address created", addressId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var addresses = await _addressRepo.GetAll();
            return Ok(addresses);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var address = await _addressRepo.GetById(id);
            if (address == null)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(address);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var addresses = await _addressRepo.GetByUserId(userId);
            return Ok(addresses);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            var rows = await _addressRepo.Update(id, latitude, longitude, country, province, city, area, locationType, addressLine);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address updated successfully" });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _addressRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address deleted successfully" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns nearby candidates for alternates or neighbours.
        // 🔗 ROUTE: GET /api/address/nearby?currentUserId=1&role=RESIDENT
        // 📥 INPUTS: currentUserId, role.
        // 📤 RETURNS: Array of nearby users with coordinates, area, and contact info.
        // ========================================================================
        [HttpGet("nearby")]
        public async Task<IActionResult> GetNearby(int currentUserId, string role = "RESIDENT")
        {
            var list = await _addressRepo.GetNearbyUsers(currentUserId, role);
            return Ok(list);
        }
    }
}
