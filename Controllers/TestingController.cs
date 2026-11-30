using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/testing")]
    public class TestingController : ControllerBase
    {
        private readonly AppDbContext db;

        public TestingController(AppDbContext context)
        {
            db = context;
        }

        // GET: api/testing
        [HttpGet]
        public IActionResult GetAll()
        {
            var addresses = db.Addresses.ToList();

            return Ok(addresses);
        }

        // GET: api/testing/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            var address = db.Addresses.Find(id);

            if (address == null)
            {
                return NotFound("Address not found");
            }

            return Ok(address);
        }
    }
}