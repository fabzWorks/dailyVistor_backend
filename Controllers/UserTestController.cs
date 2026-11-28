using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/usertest")]
    public class UserTestController : ControllerBase
    {
        private readonly AppDbContext db;

        public UserTestController(AppDbContext context)
        {
            db = context;
        }

        [HttpPost("login")]
public IActionResult Login([FromBody] TestLoginRequest request)
{
    try
    {
        var user = db.Users
            .Where(b => b.UserEmail == request.Email && b.UserPassword == request.Password)
            .Select(b => new
            {
                b.UserId,
                b.UserName,
                b.UserEmail,
                b.Role,
                // UserEntity ke baqi columns:
                b.Gender,
                b.ContactNo,
                b.AlertRadiusMeters,
                b.CreatedAt,

                // Agar Addresses table mein UserId column hai to uska data bhi aa jayega:
                Addresses = db.Addresses
                    .Where(a => a.UserId == b.UserId)
                    .ToList(),

                // Agar Role "PROVIDER" ho to ServiceProviders table ka data:
                ProviderDetails = db.ServiceProviders
                    .FirstOrDefault(p => p.UserId == b.UserId),

                // Unread notifications ki ginti:
                UnreadNotifications = db.Notifications
                    .Count(n => n.UserId == b.UserId && !n.IsRead)
            })
            .FirstOrDefault();

        if (user == null)
        {
            return Unauthorized(new { message = "Email ya password galat hai" });
        }

        return Ok(user);
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}


        // GET /api/usertest/1
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var user = db.Users
                    .Where(b => b.UserId == id)
                    .Select(b => new
                    {
                        b.UserId,
                        b.UserName,
                        b.UserEmail,
                        b.Role
                    })
                    .FirstOrDefault();

                if (user == null)
                {
                    return NotFound(new { message = "User nahi mila" });
                }

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /api/usertest/role/RESIDENT
        [HttpGet("role/{role}")]
        public IActionResult GetByRole(string role)
        {
            try
            {
                var users = db.Users
                    .Where(b => b.Role == role)
                    .OrderBy(b => b.UserName)
                    .Select(b => new
                    {
                        b.UserId,
                        b.UserName,
                        b.UserEmail,
                        b.Role
                    })
                    .ToList();

                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }

    // Login ke liye jo JSON aata hai: { "email": "...", "password": "..." }
    public class TestLoginRequest
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }
}