using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace fyp2.Controllers
{
    // User =>profiles banata, parhta, update aur delete karta hai.
    // Profile reads mein addresses aur resident subscriptions bhi milti hain.
    // 1.GetAll (GET /api/user) /test ki Users List se call hota hai
    //   smart-visitor-next/src/app/test/page.jsx.

    // 2.GetById (GET /api/user/{id}) Resident aur Visitor dashboards mein profile load karta hai
    //   smart-visitor-next/src/global/components/DashboardPage/DashboardPage.jsx aur
    //   smart-visitor-next/src/global/components/EditProfile/EditProfile.jsx.

    // 3.UpdateFullProfile (PUT /api/user/{id}/profile) shared EditProfile se call hota hai
    //   jo ResidentProfile aur VisitorProfile dono kholte hain.

    // 4.Signup (src/app/auth/components/signup/UnifiedSignup.jsx) AuthController.Register
    //   ke zariye CreateUser helper tak jata hai. Create ka POST /api/user alag endpoint hai.

    // 5.Update basic profile fields save karta hai, Delete user remove karta hai,
    //   aur UpdateRadius proximity-alert radius save karta hai. Current web screens
    //   mein Create, Update, Delete ya UpdateRadius ke direct API calls nahi mile.
    // UpdateUser helper ko Update aur UpdateFullProfile dono use karte hain.
    // Controller actions aur frontend files ki mapping README-CONTROLLERS.md mein hai.
    [ApiController]
    [Route("api/[controller]")]
    public partial class UserController : ControllerBase
    {

        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // Email aur password validate karke user account create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/user
        public async Task<IActionResult> Create(string userName, string userEmail, string userPassword, string role = "RESIDENT", string? gender = null, string? contactNo = null, string? userImage = null)
        {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // Users ki list profile fields, addresses aur resident subscriptions ke saath deta hai.
        // Frontend: Users List (/test).
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/user
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
        try
        {
            var users = await _context.Users
                .AsNoTracking()
                .AsSplitQuery()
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
                    created_at = u.CreatedAt,
                    addresses = _context.Addresses
                        .Where(a => a.UserId == u.UserId)
                        .OrderByDescending(a => a.AddressId)
                        .Select(a => new { a.AddressId, a.UserId, a.Latitude, a.Longitude, a.Country, a.Province, a.City, a.Area, a.LocationType, a.AddressLine, a.CreatedAt })
                        .ToList(),
                    subscriptions = _context.Subscriptions
                        .Where(s => s.ResidentId == u.UserId)
                        .OrderByDescending(s => s.SubscriptionId)
                        .Select(s => new { s.SubscriptionId, s.RequestId, s.ResidentId, s.ProviderId, s.ServiceId, s.ProductDetails, s.Schedule, s.VisitTime, s.VisitEndTime, s.DailyRate, s.BillingCycle, s.StartDate, s.Status, s.CreatedAt })
                        .ToList()
                })
                .ToListAsync();
            return Ok(users);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // Ek user ki profile, addresses aur resident subscriptions deta hai.
        // Frontend: Resident / Visitor Dashboard, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/user/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
        try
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
                    alertRadiusMeters = u.AlertRadiusMeters ?? 200,

                    addresses = _context.Addresses
                        .Where(a => a.UserId == u.UserId)
                        .OrderByDescending(a => a.AddressId)
                        .Select(a => new { a.AddressId, a.UserId, a.Latitude, a.Longitude, a.Country, a.Province, a.City, a.Area, a.LocationType, a.AddressLine, a.CreatedAt })
                        .ToList(),

                    subscriptions = _context.Subscriptions
                        .Where(s => s.ResidentId == u.UserId)
                        .OrderByDescending(s => s.SubscriptionId)
                        .Select(s => new { s.SubscriptionId, s.RequestId, s.ResidentId, s.ProviderId, s.ServiceId, s.ProductDetails, s.Schedule, s.VisitTime, s.VisitEndTime, s.DailyRate, s.BillingCycle, s.StartDate, s.Status, s.CreatedAt })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }

            return Ok(user);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // User ka naam, gender, contact aur profile image update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/user/{id}
        public async Task<IActionResult> Update(int id, string userName, string? gender = null, string? contactNo = null, string? userImage = null)
        {
        try
        {
            var rows = await UpdateUser(id, userName, null, null, gender, contactNo, userImage);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User updated successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // Profile aur optional password update karta hai. Diye gaye data par address aur provider settings bhi save karta hai.
        // Frontend: Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/user/{id}/profile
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
        try
        {
            if (credentials?.NewPassword is { } newPassword)
            {
                if (newPassword.Length < 6 || string.IsNullOrWhiteSpace(newPassword))
                {
                    return BadRequest(new { message = "New password must be at least 6 characters long." });
                }
                userPassword = newPassword;
            }

            await UpdateUser(id, userName, userEmail, userPassword, gender, contactNo);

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
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // User ID se account delete karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/user/{id}
        public async Task<IActionResult> Delete(int id)
        {
        try
        {
            var rows = await _context.Users.Where(u => u.UserId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User deleted successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // User ke proximity-alert radius ko meters mein save karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/user/{id}/radius
        public async Task<IActionResult> UpdateRadius(int id, int meters)
        {
        try
        {
            await _context.Users.Where(u => u.UserId == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.AlertRadiusMeters, meters));
            return Ok(new { message = "Alert radius updated successfully", radiusMeters = meters });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // Naya user account database mein save karta hai.
        // Endpoint: Backend helper.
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

        // User ki profile fields database mein update karta hai.
        // Endpoint: Backend helper.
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
