using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;
using System.Text.Json;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserRepository _userRepo;
        private readonly AddressRepository _addressRepo;
        private readonly ServiceProviderRepository _providerRepo;
        private readonly ServiceRepository _serviceRepo;

        public AuthController(
            UserRepository userRepo,
            AddressRepository addressRepo,
            ServiceProviderRepository providerRepo,
            ServiceRepository serviceRepo)
        {
            _userRepo = userRepo;
            _addressRepo = addressRepo;
            _providerRepo = providerRepo;
            _serviceRepo = serviceRepo;
        }

        [HttpPost("register")]
        [HttpPost("/api/residents/signup")]
        [HttpPost("/api/visitors/signup")]
        public async Task<IActionResult> Register([FromBody] JsonElement body)
        {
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

            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            var existingUser = await _userRepo.GetUserByEmail(userEmail);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            int userId = await _userRepo.CreateUser(userName, userEmail, userPassword, role, gender, contactNo);

            // Optional Address
            if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
            {
                decimal lat = latProp.GetDecimal();
                decimal lon = lonProp.GetDecimal();
                string country = GetString(body, "country");
                string province = GetString(body, "province");
                string city = GetString(body, "city");
                string area = GetString(body, "area");
                string addressLine = GetString(body, "addressLine", "address");
                await _addressRepo.Create(userId, lat, lon, country, province, city, area, "Home", addressLine);
            }

            // Optional Provider entry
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
                await _providerRepo.Create(userId, radius, serviceId);
            }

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

        [HttpPost("login")]
        [HttpPost("/api/residents/login")]
        [HttpPost("/api/visitors/login")]
        public async Task<IActionResult> Login([FromBody] JsonElement body)
        {
            string email = GetString(body, "email", "userEmail");
            string password = GetString(body, "password", "userPassword");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return BadRequest(new { message = "Please enter email and password" });
            }

            var user = await _userRepo.Login(email, password);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            int userId = (int)user.user_id;
            string userEmail = (string)user.user_email;
            string role = (string)user.role;
            string name = (string)user.user_name;
            int alertRadiusMeters = 200;
            try {
                if (user.alert_radius_meters != null) {
                    alertRadiusMeters = (int)user.alert_radius_meters;
                }
            } catch {}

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
                    gender = user.gender,
                    contactNo = user.contact_no,
                    alertRadiusMeters
                }
            });
        }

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
