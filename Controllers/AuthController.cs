// Login aur signup request read karke user account verify ya create karta hai.

using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // Manages user registration, sign in, role detection, and session initialization
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserController _userController;
        private readonly AddressController _addressController;
        private readonly ServiceProviderController _providerController;
        private readonly AppDbContext _context;

        // SEARCH ID: BACKEND_AUTH_CONTROLLER_AUTH_CONTROLLER_AUTH_CONTROLLER
        // Controller ko uski database aur service dependencies deta hai.
        public AuthController(
            UserController userController,
            AddressController addressController,
            ServiceProviderController providerController,
            AppDbContext context)
        {
            _userController = userController;
            _addressController = addressController;
            _providerController = providerController;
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
        [HttpPost("/api/residents/signup")]
        [HttpPost("/api/visitors/signup")]
        // Signup ke JSON se form values leta hai aur role ke hisaab se account setup karta hai.
        public async Task<IActionResult> Register([FromBody] JsonElement body)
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
            int userId = await _userController.CreateUser(userName, userEmail, userPassword, role, gender, contactNo, userImage);
            // SEARCH ID: AUTH_SIGNUP_USER_INSERT
            // RELATED SEARCH ID: AUTH_SIGNUP

            // 4. Save optional initial address if coordinates sent
            decimal? signupLatitude = null;
            decimal? signupLongitude = null;
            if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
            {
                decimal lat = latProp.GetDecimal();
                decimal lon = lonProp.GetDecimal();
                signupLatitude = lat;
                signupLongitude = lon;
                string country = GetString(body, "country");
                string province = GetString(body, "province");
                string city = GetString(body, "city");
                string area = GetString(body, "area");
                string addressLine = GetString(body, "addressLine", "address");
                await _addressController.InsertAddress(userId, lat, lon, country, province, city, area, "Home", addressLine);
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
                await _providerController.InsertServiceProvider(userId, radius, serviceId);

                // Naye visitor ke service radius ke andar rehne wale residents ko persistent banner notification bhejta hai.
                if (signupLatitude.HasValue && signupLongitude.HasValue && radius > 0)
                {
                    await NotifyResidentsAboutNewVisitor(
                        userName, serviceId, radius, signupLatitude.Value, signupLongitude.Value);
                }
            }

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
        // SEARCH ID: AUTH_SIGNUP

        private async Task NotifyResidentsAboutNewVisitor(
            string providerName, int serviceId, int radiusKm, decimal providerLatitude, decimal providerLongitude)
        {
            var residentIds = await _context.Users
                .Where(user => user.Role.ToUpper() == "RESIDENT")
                .Select(user => user.UserId)
                .ToListAsync();
            if (residentIds.Count == 0) return;

            var residentAddresses = await _context.Addresses
                .Where(address => residentIds.Contains(address.UserId))
                .Select(address => new { address.UserId, address.Latitude, address.Longitude })
                .ToListAsync();
            var nearbyResidentIds = residentAddresses
                .Where(address => DistanceKm(providerLatitude, providerLongitude, address.Latitude, address.Longitude) <= radiusKm)
                .Select(address => address.UserId)
                .Distinct()
                .ToList();
            if (nearbyResidentIds.Count == 0) return;

            var serviceName = await _context.Services
                .Where(service => service.ServiceId == serviceId)
                .Select(service => service.Service)
                .FirstOrDefaultAsync() ?? "delivery";
            var message = $"{providerName} has joined your area as a {serviceName} visitor and is accepting service requests.";
            var notifications = nearbyResidentIds.Select(residentId => new fyp2.Models.Notification
            {
                UserId = residentId,
                Title = "New visitor in your area",
                Message = message,
                Type = "NEW_VISITOR"
            });
            _context.Notifications.AddRange(notifications);
            await _context.SaveChangesAsync();
        }

        private static double DistanceKm(decimal latitude1, decimal longitude1, decimal latitude2, decimal longitude2)
        {
            const double earthRadiusKm = 6371.0;
            static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

            var dLat = ToRadians((double)(latitude2 - latitude1));
            var dLon = ToRadians((double)(longitude2 - longitude1));
            var lat1 = ToRadians((double)latitude1);
            var lat2 = ToRadians((double)latitude2);
            var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2), 2);
            return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        // 📥 INPUT: JSON body with email and password
        // SEARCH ID: AUTH_LOGIN
        // Credentials verify karke signed-in user ki details deta hai.
        // Frontend: Unified Login.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/auth/login
        // Endpoint: POST /api/residents/login
        // Endpoint: POST /api/visitors/login
        [HttpPost("login")]
        [HttpPost("/api/residents/login")]
        [HttpPost("/api/visitors/login")]
        // Email aur password verify karke session ke liye user ki fields aur role return karta hai.
        public async Task<IActionResult> Login([FromBody] JsonElement body)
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
