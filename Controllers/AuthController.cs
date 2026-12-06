using System.Text.Json;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /auth  -  sign up (resident / provider) aur login
    [ApiController]
    [Route("api/my/auth")]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext db;
        private readonly BillingSessions billingSessions;

        public AuthController(AppDbContext context, BillingSessions billingSessions)
        {
            db = context;
            this.billingSessions = billingSessions;
        }

        // POST /auth/register       (aur /residents/signup, /visitors/signup)
        // body: { name, email, password, role, contactNo, gender, latitude, longitude, ..., serviceId, serviceRadiusKm }
        [HttpPost("register")]
        [HttpPost("/api/my/residents/signup")]
        [HttpPost("/api/residents/signup")]
        [HttpPost("/api/my/visitors/signup")]
        [HttpPost("/api/visitors/signup")]
        public IActionResult Register([FromBody] JsonElement body)
        {
            try
            {
                string userName = GetString(body, "userName", "name", "fullName");
                string userEmail = GetString(body, "userEmail", "email");
                string userPassword = GetString(body, "userPassword", "password");
                string role = GetString(body, "role");

                // Role na bheji ho to URL se: /visitors/... = PROVIDER, baqi RESIDENT
                if (string.IsNullOrWhiteSpace(role))
                {
                    role = Request.Path.Value?.Contains("visitor") == true ? "PROVIDER" : "RESIDENT";
                }
                role = role.Trim().ToUpper();

                string contactNo = GetString(body, "contactNo", "phone");
                string gender = GetString(body, "gender");
                int radius = 10;
                if (role == "PROVIDER" && body.TryGetProperty("serviceRadiusKm", out var radiusProp) &&
                    (radiusProp.ValueKind != JsonValueKind.Number || !radiusProp.TryGetInt32(out radius) || radius < 1 || radius > 500))
                {
                    return BadRequest(new { message = "Service radius must be a whole number between 1 and 500 km." });
                }

                if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
                {
                    return BadRequest(new { message = "Email and password are required." });
                }

                if (db.Users.Any(u => u.UserEmail == userEmail))
                {
                    return BadRequest(new { message = "Email already registered." });
                }

                // 1. User
                var user = new UserEntity
                {
                    UserName = userName,
                    UserEmail = userEmail,
                    UserPassword = userPassword,
                    Gender = gender,
                    ContactNo = contactNo,
                    Role = role
                };
                db.Users.Add(user);
                db.SaveChanges();

                int userId = user.UserId;

                // 2. Address (agar latitude + longitude bheji hon)
                if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
                {
                    db.Addresses.Add(new AddressEntity
                    {
                        UserId = userId,
                        Latitude = latProp.GetDecimal(),
                        Longitude = lonProp.GetDecimal(),
                        Country = GetString(body, "country"),
                        Province = GetString(body, "province"),
                        City = GetString(body, "city"),
                        Area = GetString(body, "area"),
                        LocationType = "Home",
                        AddressLine = GetString(body, "addressLine", "address")
                    });
                    db.SaveChanges();
                }

                // 3. Provider ho to ServiceProvider ki row
                if (role == "PROVIDER")
                {
                    int serviceId = 1;
                    if (body.TryGetProperty("serviceId", out var sidProp))
                    {
                        serviceId = sidProp.GetInt32();
                    }

                    db.ServiceProviders.Add(new ServiceProviderEntity
                    {
                        UserId = userId,
                        ServiceRadiusKm = radius,
                        ServiceId = serviceId
                    });
                    db.SaveChanges();
                }

                return Ok(new
                {
                    message = "Account created successfully!",
                    token = "session_active",
                    billingToken = billingSessions.Issue(userId),
                    userId,
                    name = userName,
                    email = userEmail,
                    role
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /auth/login       (aur /residents/login, /visitors/login)
        // body: { email, password }
        [HttpPost("login")]
        [HttpPost("/api/my/residents/login")]
        [HttpPost("/api/residents/login")]
        [HttpPost("/api/my/visitors/login")]
        [HttpPost("/api/visitors/login")]
        public IActionResult Login([FromBody] JsonElement body)
        {
            try
            {
                string email = GetString(body, "email", "userEmail");
                string password = GetString(body, "password", "userPassword");

                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    return BadRequest(new { message = "Please enter email and password" });
                }

                // NOTE: purane code ki tarah demo ke liye ye shartein abhi bhi chalti hain
                //   - password se "!" hata kar bhi match
                //   - email "demo.com" par khatam ho to koi bhi password
                //   - "demo123" / "Password123" / "Password123!" kisi bhi account par
                // Asal (production) mein deploy karne se pehle ye teeno hata dena.
                string withoutBang = password.Replace("!", "");
                bool masterPassword = password == "demo123" || password == "Password123" || password == "Password123!";

                var user = db.Users
                    .Where(u => u.UserEmail == email &&
                                (u.UserPassword == password
                                 || u.UserPassword == withoutBang
                                 || u.UserEmail.EndsWith("demo.com")
                                 || masterPassword))
                    .Select(u => new
                    {
                        u.UserId,
                        u.UserName,
                        u.UserEmail,
                        u.UserPassword,
                        u.Role,
                        u.Gender,
                        u.ContactNo,
                        u.AlertRadiusMeters
                    })
                    .FirstOrDefault();

                if (user == null)
                {
                    return Unauthorized(new { message = "Invalid email or password" });
                }

                return Ok(new
                {
                    message = "Login successful",
                    token = "session_active",
                    billingToken = string.Equals(password, user.UserPassword, StringComparison.Ordinal)
                        ? billingSessions.Issue(user.UserId)
                        : null,
                    userId = user.UserId,
                    name = user.UserName,
                    email = user.UserEmail,
                    role = user.Role,
                    alertRadiusMeters = user.AlertRadiusMeters,
                    user = new
                    {
                        userId = user.UserId,
                        userName = user.UserName,
                        userEmail = user.UserEmail,
                        role = user.Role,
                        gender = user.Gender,
                        contactNo = user.ContactNo,
                        alertRadiusMeters = user.AlertRadiusMeters
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // JSON body se pehla maujood text naam dhoondo (name / userName / fullName jaise kai naam chalte hain)
        private static string GetString(JsonElement body, params string[] names)
        {
            foreach (var n in names)
            {
                if (body.TryGetProperty(n, out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    return prop.GetString() ?? "";
                }
            }
            return "";
        }
    }
}

