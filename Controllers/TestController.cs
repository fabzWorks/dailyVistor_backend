using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        // Backend connectivity test ke liye simple success response deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/test
        [HttpGet]
        public IActionResult Get()
        {
            return Ok("API is working fine 🚀");
        }
    }
}
