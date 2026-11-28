using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 👥 ALTERNATE CONTROLLER (/api/alternates)
    // Endpoints for neighbours (residents) and backup colleagues (providers)
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/alternates")]
    public class AlternateController : ControllerBase
    {
        private readonly AlternateRepository _altRepo;

        public AlternateController(AlternateRepository altRepo)
        {
            _altRepo = altRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns list of alternates (neighbours or backup providers).
        // 🔗 ROUTE: GET /api/alternates/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of alternates added by this user.
        // ========================================================================
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var list = await _altRepo.GetByUser(userId);
            return Ok(list);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Adds a new alternate.
        // 🔗 ROUTE: POST /api/alternates
        // 📥 INPUTS: userId, userRole, name, phone, address, locationNote, alternateType.
        // 💾 SAVES: Writes a new row to Alternate table.
        // 📤 RETURNS: The newly created alternateId.
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(
            int userId, 
            string userRole, 
            string name, 
            string phone, 
            string? address = null, 
            string? locationNote = null, 
            string alternateType = "NEIGHBOUR")
        {
            int altId = await _altRepo.Create(userId, userRole, name, phone, address, locationNote, alternateType);
            return Ok(new { message = "Alternate added successfully!", alternateId = altId });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Removes an alternate.
        // 🔗 ROUTE: DELETE /api/alternates/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Deletes row from Alternate table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
            await _altRepo.Delete(id, userId);
            return Ok(new { message = "Alternate removed successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Updates status of an alternate (e.g., Accepting request).
        // 🔗 ROUTE: PUT /api/alternates/1/status?status=ACTIVE
        // 📥 INPUTS: id, status.
        // 💾 SAVES: Updates status in Alternate table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
            await _altRepo.UpdateStatus(id, status);
            return Ok(new { message = "Alternate status updated", status });
        }
    }
}
