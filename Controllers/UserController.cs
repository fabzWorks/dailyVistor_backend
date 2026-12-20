// User profile parhne aur edit karne ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: UserController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace fyp2.Controllers
{
    // 👤 USER CONTROLLER (/api/user)
    // Endpoints for user profiles, settings, and proximity alert radius
    [ApiController]
    [Route("api/[controller]")]
    public partial class UserController : ControllerBase
    {

        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_USER_CONTROLLER
        private readonly AppDbContext _context;

        public UserController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_USER_CONTROLLER

        // 📌 ENDPOINT 1: Create a user
        // 🔗 ROUTE: POST /api/user
        // 📥 INPUT: userName, userEmail, userPassword, role
        // 💾 DATABASE: INSERT into User table
        // 📤 OUTPUT: 201 Created with userId
        // 📱 USED IN SCREEN: Register Screen (RegisterView)
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_CREATE
        [HttpPost]
        public async Task<IActionResult> Create(string userName, string userEmail, string userPassword, string role = "RESIDENT", string? gender = null, string? contactNo = null, string? userImage = null)
        {
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            bool emailExists = await _context.Users.AnyAsync(u => u.UserEmail == userEmail);
            if (emailExists)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            int id = await CreateUser(userName, userEmail, userPassword, role, gender, contactNo, userImage);
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "User created successfully", userId = id });
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_CREATE

        // 📌 ENDPOINT 2: Get all users
        // 🔗 ROUTE: GET /api/user
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM User
        // 📤 OUTPUT: List of user profiles
        // 📱 USED IN SCREEN: Resident Profile -> Add Neighbor & Visitor Profile -> Find Nearby Co-workers (ResidentProfileView, VisitorProfileView)
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_GET_ALL
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _context.Users
                .OrderBy(u => u.UserId)
                .Select(u => new
                {
                    user_id = u.UserId,
                    user_name = u.UserName,
                    user_email = u.UserEmail,
                    gender = u.Gender,
                    contact_no = u.ContactNo,
                    role = u.Role,
                    user_image = u.UserImage,
                    alert_radius_meters = u.AlertRadiusMeters,
                    created_at = u.CreatedAt
                })
                .ToListAsync();
            return Ok(users);
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_GET_ALL

        // 📌 ENDPOINT 3: Get 1 user by ID
        // 🔗 ROUTE: GET /api/user/{id}
        // 📥 INPUT: id (user_id)
        // 💾 DATABASE: SELECT FROM User WHERE user_id = @id
        // 📤 OUTPUT: User profile or 404
        // 📱 USED IN SCREEN: Resident Profile (ResidentProfileView) & Visitor Profile (VisitorProfileView)
        // SEARCH ID: PROFILE_LOAD
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => new
                {
                    userId = u.UserId,
                    userName = u.UserName,
                    userEmail = u.UserEmail,
                    role = u.Role,
                    gender = u.Gender,
                    contactNo = u.ContactNo,
                    userImage = u.UserImage,
                    alertRadiusMeters = u.AlertRadiusMeters ?? 200
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }

            return Ok(user);
        }
        // SEARCH ID: PROFILE_LOAD

        // 📌 ENDPOINT 4: Update basic user fields
        // 🔗 ROUTE: PUT /api/user/{id}
        // 📥 INPUT: id, userName, gender, contactNo, userImage
        // 💾 DATABASE: UPDATE User table
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Edit Profile Screen (RegisterView isEditMode: true)
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_UPDATE
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string userName, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            var rows = await UpdateUser(id, userName, null, null, gender, contactNo, userImage);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User updated successfully" });
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_UPDATE

        // 📌 ENDPOINT 5: Update full profile (User + Address + Provider info)
        // 🔗 ROUTE: PUT /api/user/{id}/profile
        // 📥 INPUT: id, name, email, password, gender, contactNo, address details, GPS coordinates
        // 💾 DATABASE:
        //    1. Updates User table
        //    2. Upserts Address table
        //    3. Updates ServiceProvider table (if provider)
        // 📤 OUTPUT: Updated profile object
        // 📱 USED IN SCREEN: Edit Profile & Change Location (RegisterView, ResidentProfileView, VisitorProfileView)
        // SEARCH ID: PROFILE_EDIT
        [HttpPut("{id}/profile")]
        public async Task<IActionResult> UpdateFullProfile(
            int id,
            string userName,
            string? userEmail = null,
            string? userPassword = null,
            string? gender = null,
            string? contactNo = null,
            string? country = null,
            string? province = null,
            string? city = null,
            string? area = null,
            string? addressLine = null,
            decimal? latitude = null,
            decimal? longitude = null,
            int? serviceId = null,
            int? serviceRadiusKm = null,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ProfileCredentials? credentials = null,
            [FromServices] AddressController? addressController = null,
            [FromServices] ServiceProviderController? providerController = null)
        {
            if (credentials?.NewPassword is { } newPassword)
            {
                if (newPassword.Length < 6 || string.IsNullOrWhiteSpace(newPassword))
                    return BadRequest(new { message = "New password must be at least 6 characters long." });
                userPassword = newPassword;
            }

            // 1. Update User table
            await UpdateUser(id, userName, userEmail, userPassword, gender, contactNo);

            // 2. Update Address if coordinates or addressLine/area are provided
            if (addressController != null && (latitude.HasValue || !string.IsNullOrWhiteSpace(area) || !string.IsNullOrWhiteSpace(addressLine)))
            {
                decimal lat = latitude ?? 33.65411671m;
                decimal lng = longitude ?? 73.08904356m;
                await addressController.UpsertUserAddress(
                    id,
                    lat,
                    lng,
                    country ?? "Pakistan",
                    province ?? "Punjab",
                    city ?? "Islamabad",
                    area ?? "Islamabad",
                    "Home",
                    addressLine ?? area
                );
            }

            // 3. Update ServiceProvider if serviceId or serviceRadiusKm provided
            if (providerController != null && (serviceId.HasValue || serviceRadiusKm.HasValue))
            {
                int radius = serviceRadiusKm ?? 5;
                int sId = serviceId ?? 1;
                await providerController.UpdateServiceProvider(id, radius, sId);
            }

            var updatedUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            var primaryAddress = addressController == null
                ? null
                : await _context.Addresses
                    .Where(a => a.UserId == id)
                    .OrderByDescending(a => a.AddressId)
                    .FirstOrDefaultAsync();

            object? userObj = null;
            if (updatedUser != null)
            {
                userObj = new
                {
                    userId = updatedUser.UserId,
                    userName = updatedUser.UserName,
                    userEmail = updatedUser.UserEmail,
                    role = updatedUser.Role,
                    gender = updatedUser.Gender,
                    contactNo = updatedUser.ContactNo,
                    userImage = updatedUser.UserImage,
                    alertRadiusMeters = updatedUser.AlertRadiusMeters ?? 200
                };
            }

            object? addressObj = null;
            if (primaryAddress != null)
            {
                addressObj = new
                {
                    addressId = primaryAddress.AddressId,
                    userId = primaryAddress.UserId,
                    latitude = primaryAddress.Latitude,
                    longitude = primaryAddress.Longitude,
                    country = primaryAddress.Country,
                    province = primaryAddress.Province,
                    city = primaryAddress.City,
                    area = primaryAddress.Area,
                    locationType = primaryAddress.LocationType,
                    addressLine = primaryAddress.AddressLine,
                    createdAt = primaryAddress.CreatedAt?.ToString()
                };
            }

            return Ok(new
            {
                message = "Profile updated successfully!",
                user = userObj,
                address = addressObj
            });
        }
        // SEARCH ID: PROFILE_EDIT

        // 📌 ENDPOINT 6: Delete user
        // 🔗 ROUTE: DELETE /api/user/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM User WHERE user_id = @id
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Admin / Account Deletion
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_DELETE
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _context.Users.Where(u => u.UserId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User deleted successfully" });
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_DELETE

        // 📌 ENDPOINT 7: Update resident proximity alert radius
        // 🔗 ROUTE: PUT /api/user/{id}/radius?meters=200
        // 📥 INPUT: id, meters
        // 💾 DATABASE: UPDATE User SET alert_radius_meters = @meters
        // 📤 OUTPUT: Success message and new radius
        // 📱 USED IN SCREEN: Resident Profile -> Proximity Alert Radius (ResidentProfileView)
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_UPDATE_RADIUS
        [HttpPut("{id}/radius")]
        public async Task<IActionResult> UpdateRadius(int id, int meters)
        {
            await _context.Users.Where(u => u.UserId == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.AlertRadiusMeters, meters));
            return Ok(new { message = "Alert radius updated successfully", radiusMeters = meters });
        }
        // SEARCH ID: BACKEND_USER_CONTROLLER_USER_CONTROLLER_UPDATE_RADIUS

        // 📌 FUNCTION 1: Create a new user account
        // 📥 INPUT: userName, userEmail, userPassword, role ('RESIDENT'/'PROVIDER'), contactNo
        // 💾 DATABASE: INSERT into User table
        // 📤 OUTPUT: The newly generated user_id
        // 📱 USED IN SCREEN: Register Screen (RegisterView)
        internal async Task<int> CreateUser(string userName, string userEmail, string userPassword, string role, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            var user = new UserProfile
            {
                UserName = userName, UserEmail = userEmail, UserPassword = userPassword,
                Gender = gender, ContactNo = contactNo, Role = role, UserImage = userImage
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user.UserId;
        }

        // 📌 FUNCTION 5: Update user profile fields
        // 📥 INPUT: id, userName, userEmail, userPassword, gender, contactNo, userImage
        // 💾 DATABASE: UPDATE User table
        // 📤 OUTPUT: Rows affected (1)
        private async Task<int> UpdateUser(int id, string userName, string? userEmail = null, string? userPassword = null, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            return await _context.Users.Where(u => u.UserId == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.UserName, userName)
                    .SetProperty(u => u.UserEmail, u => userEmail ?? u.UserEmail)
                    .SetProperty(u => u.UserPassword, u => userPassword != null && userPassword != "" ? userPassword : u.UserPassword)
                    .SetProperty(u => u.Gender, u => gender ?? u.Gender)
                    .SetProperty(u => u.ContactNo, u => contactNo ?? u.ContactNo)
                    .SetProperty(u => u.UserImage, u => userImage ?? u.UserImage));
        }
    }
}
