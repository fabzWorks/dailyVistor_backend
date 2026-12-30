// Login aur signup request read karke user account verify ya create karta hai.

using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // Manages user registration, sign in, role detection, and session initialization
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;

        // SEARCH ID: BACKEND_AUTH_CONTROLLER_AUTH_CONTROLLER_AUTH_CONTROLLER
        // Controller ko uski database aur service dependencies deta hai.
        public AuthController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_AUTH_CONTROLLER_AUTH_CONTROLLER_AUTH_CONTROLLER

        // 📥 INPUT: JSON body with userName, userEmail, userPassword, role, contactNo, coordinates
        //      1. INSERT into User table
        //      2. If coordinates provided -> INSERT into Address table
        //      3. If role is PROVIDER -> INSERT into ServiceProvider table
        // SEARCH ID: AUTH_SIGNUP
        // Account create karta hai aur role ke mutabiq address aur provider setup save karta hai.
        // Frontend: Unified Signup.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/auth/register
        // Endpoint: POST /api/residents/signup
        // Endpoint: POST /api/visitors/signup
        [HttpPost("register")]
        // Signup ke JSON se form values leta hai aur role ke hisaab se account setup karta hai.
        public async Task<IActionResult> Register([FromBody] JsonElement body)
        {
        try
        {
            // 1. Read input values safely
            string userName = GetString(body, "userName", "name", "fullName");
            string userEmail = GetString(body, "userEmail", "email");
            string userPassword = GetString(body, "userPassword", "password");
            string role = GetString(body, "role");
            if (string.IsNullOrWhiteSpace(role))
            {
                role = Request.Path.Value?.Contains("visitor") == true ? "PROVIDER" : "RESIDENT";
            }
            role = role.Trim().ToUpper();

            string contactNo = GetString(body, "contactNo", "phone");
            string gender = GetString(body, "gender");
            string userImage = GetString(body, "userImage");

            // SEARCH ID: AUTH_SIGNUP_REQUEST_VALIDATION
            // RELATED SEARCH ID: AUTH_SIGNUP
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }
            // SEARCH ID: AUTH_SIGNUP_REQUEST_VALIDATION
            // RELATED SEARCH ID: AUTH_SIGNUP

            // 2. Check if email already exists
            bool emailExists = await _context.Users.AnyAsync(u => u.UserEmail == userEmail);
            if (emailExists)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            // 3. Save user to database
            // SEARCH ID: AUTH_SIGNUP_USER_INSERT
            // RELATED SEARCH ID: AUTH_SIGNUP
            var user = new UserProfile
            {
                UserName = userName,
                UserEmail = userEmail,
                UserPassword = userPassword,
                Role = role,
                Gender = gender,
                ContactNo = contactNo,
                UserImage = userImage
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            int userId = user.UserId;
            // SEARCH ID: AUTH_SIGNUP_USER_INSERT
            // RELATED SEARCH ID: AUTH_SIGNUP

            // 4. Save optional initial address if coordinates sent
            if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
            {
                decimal lat = latProp.GetDecimal();
                decimal lon = lonProp.GetDecimal();
                string country = GetString(body, "country");
                string province = GetString(body, "province");
                string city = GetString(body, "city");
                string area = GetString(body, "area");
                string addressLine = GetString(body, "addressLine", "address");
                var address = new Address
                {
                    UserId = userId,
                    Latitude = lat,
                    Longitude = lon,
                    Country = country,
                    Province = province,
                    City = city,
                    Area = area,
                    LocationType = "Home",
                    AddressLine = addressLine
                };
                _context.Addresses.Add(address);
            }

            // 5. If provider role, create initial ServiceProvider profile
            if (role == "PROVIDER")
            {
                int serviceId = 1;
                if (body.TryGetProperty("serviceId", out var sidProp))
                {
                    serviceId = sidProp.GetInt32();
                }
                int radius = 10;
                if (body.TryGetProperty("serviceRadiusKm", out var radProp))
                {
                    radius = radProp.GetInt32();
                }
                _context.ServiceProviders.Add(new ServiceProviderProfile
                {
                    UserId = userId,
                    ServiceId = serviceId,
                    ServiceRadiusKm = radius,
                    Rating = 5.0m
                });
            }

            await _context.SaveChangesAsync();

            // 6. Return response
            return Ok(new
            {
                message = "Account created successfully!",
                token = "session_active",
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
        // SEARCH ID: AUTH_SIGNUP

        // 📥 INPUT: JSON body with email and password
        // SEARCH ID: AUTH_LOGIN
        // Credentials verify karke signed-in user ki details deta hai.
        // Frontend: Unified Login.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/auth/login
        // Endpoint: POST /api/residents/login
        // Endpoint: POST /api/visitors/login
        [HttpPost("login")]
        // Email aur password verify karke session ke liye user ki fields aur role return karta hai.
        public async Task<IActionResult> Login([FromBody] JsonElement body)
        {
        try
        {
            string email = GetString(body, "email", "userEmail");
            string password = GetString(body, "password", "userPassword");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return BadRequest(new { message = "Please enter email and password" });
            }

            // Query database for matching user
            var user = await _context.Users
                .Where(u => u.UserEmail == email && u.UserPassword == password)
                .Select(u => new
                {
                    u.UserId,
                    u.UserEmail,
                    u.UserName,
                    u.Role,
                    u.Gender,
                    u.ContactNo,
                    u.UserImage,
                    u.AlertRadiusMeters
                })
                .FirstOrDefaultAsync();
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            int userId = user.UserId;
            string userEmail = user.UserEmail;
            string role = user.Role;
            string name = user.UserName;
            int alertRadiusMeters = user.AlertRadiusMeters ?? 200;

            return Ok(new
            {
                message = "Login successful",
                token = "session_active",
                userId,
                name,
                email = userEmail,
                role,
                alertRadiusMeters,
                user = new
                {
                    userId,
                    userName = name,
                    userEmail = userEmail,
                    role,
                    gender = user.Gender,
                    contactNo = user.ContactNo,
                    userImage = user.UserImage,
                    alertRadiusMeters
                }
            });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: AUTH_LOGIN

        // 🛠️ HELPER FUNCTION: Read string parameter safely from JSON
        // SEARCH ID: BACKEND_AUTH_CONTROLLER_AUTH_CONTROLLER_GET_STRING
        // JSON se diye gaye naam ki text value parhta hai.
        // Endpoint: Backend helper.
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
        // SEARCH ID: BACKEND_AUTH_CONTROLLER_AUTH_CONTROLLER_GET_STRING
    }
}
