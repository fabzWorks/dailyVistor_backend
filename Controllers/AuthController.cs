// Login aur signup request read karke user account verify ya create karta hai.

// 🎓 BEGINNER GUIDE — CONTROLLER: AuthController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace fyp2.Controllers
{
    // 🔐 AUTH CONTROLLER (/api/auth)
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

        // 📌 ENDPOINT 1: Register / Sign up a new Resident or Visitor
        // 🔗 ROUTES: POST /api/auth/register, POST /api/residents/signup, POST /api/visitors/signup
        // 📥 INPUT: JSON body with userName, userEmail, userPassword, role, contactNo, coordinates
        // 💾 DATABASE:
        //      1. INSERT into User table
        //      2. If coordinates provided -> INSERT into Address table
        //      3. If role is PROVIDER -> INSERT into ServiceProvider table
        // 📤 OUTPUT: 200 OK with new userId, token, and user profile
        // 📱 USED IN SCREEN: Register Screen (RegisterView)
        // SEARCH ID: AUTH_SIGNUP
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
            if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
            {
                decimal lat = latProp.GetDecimal();
                decimal lon = lonProp.GetDecimal();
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

        // 📌 ENDPOINT 2: User Login (Resident or Visitor)
        // 🔗 ROUTES: POST /api/auth/login, POST /api/residents/login, POST /api/visitors/login
        // 📥 INPUT: JSON body with email and password
        // 💾 DATABASE: SELECT from User WHERE user_email = @email AND user_password = @password
        // 📤 OUTPUT: 200 OK with user object, token, and role (or 401 Unauthorized)
        // 📱 USED IN SCREEN: Login Screen (LoginView) & Landing Quick Demo (LandingView)
        // SEARCH ID: AUTH_LOGIN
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
