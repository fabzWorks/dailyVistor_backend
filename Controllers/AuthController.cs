
using System.Text.Json;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/my/auth")]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext db;
        private readonly IPasswordHasher<UserEntity> passwordHasher;

        public AuthController(
            AppDbContext context,
            IPasswordHasher<UserEntity> hasher)
        {
            db = context;
            passwordHasher = hasher;
        }

        // REGISTER
        [HttpPost("register")]
        [HttpPost("/api/my/residents/signup")]
        [HttpPost("/api/residents/signup")]
        [HttpPost("/api/my/visitors/signup")]
        [HttpPost("/api/visitors/signup")]
        public async Task<IActionResult> Register([FromBody] JsonElement body)
        {
            try
            {
                string userName = GetString(body, "userName", "name", "fullName");
                string userEmail = GetString(body, "userEmail", "email").Trim();
                string userPassword = GetString(body, "userPassword", "password");
                string role = GetString(body, "role");

                if (string.IsNullOrWhiteSpace(role))
                {
                    role = Request.Path.Value?.Contains("visitor") == true
                        ? "PROVIDER"
                        : "RESIDENT";
                }

                role = role.Trim().ToUpperInvariant();

                string contactNo = GetString(body, "contactNo", "phone");
                string gender = GetString(body, "gender");

                if (string.IsNullOrWhiteSpace(userEmail) ||
                    string.IsNullOrWhiteSpace(userPassword))
                {
                    return BadRequest(new
                    {
                        message = "Email and password are required."
                    });
                }

                if (role != "RESIDENT" && role != "PROVIDER")
                {
                    return BadRequest(new
                    {
                        message = "Invalid role."
                    });
                }

                bool emailExists = await db.Users
                    .AnyAsync(u => u.UserEmail == userEmail);

                if (emailExists)
                {
                    return BadRequest(new
                    {
                        message = "Email already registered."
                    });
                }

                // Validate coordinates if supplied
                decimal latitude = 0;
                decimal longitude = 0;

                bool hasLatitude = body.TryGetProperty("latitude", out var latProp);
                bool hasLongitude = body.TryGetProperty("longitude", out var lonProp);

                if (hasLatitude != hasLongitude)
                {
                    return BadRequest(new
                    {
                        message = "Both latitude and longitude are required together."
                    });
                }

                if (hasLatitude &&
                    (!latProp.TryGetDecimal(out latitude) ||
                     !lonProp.TryGetDecimal(out longitude)))
                {
                    return BadRequest(new
                    {
                        message = "Invalid latitude or longitude."
                    });
                }

                // Provider defaults
                int serviceId = 1;
                int radius = 10;

                if (body.TryGetProperty("serviceId", out var sidProp) &&
                    !sidProp.TryGetInt32(out serviceId))
                {
                    return BadRequest(new { message = "Invalid serviceId." });
                }

                if (body.TryGetProperty("serviceRadiusKm", out var radProp) &&
                    !radProp.TryGetInt32(out radius))
                {
                    return BadRequest(new { message = "Invalid serviceRadiusKm." });
                }

                if (role == "PROVIDER" && (serviceId <= 0 || radius <= 0))
                {
                    return BadRequest(new
                    {
                        message = "Service ID and radius must be positive."
                    });
                }

                // Hash password before saving
                var user = new UserEntity
                {
                    UserName = userName,
                    UserEmail = userEmail,
                    UserPassword = passwordHasher.HashPassword(null!, userPassword),
                    Gender = gender,
                    ContactNo = contactNo,
                    Role = role
                };

                // Save user, address and provider in one transaction
                await using var transaction =
                    await db.Database.BeginTransactionAsync();

                db.Users.Add(user);
                await db.SaveChangesAsync();

                int userId = user.UserId;

                if (hasLatitude && hasLongitude)
                {
                    db.Addresses.Add(new AddressEntity
                    {
                        UserId = userId,
                        Latitude = latitude,
                        Longitude = longitude,
                        Country = GetString(body, "country"),
                        Province = GetString(body, "province"),
                        City = GetString(body, "city"),
                        Area = GetString(body, "area"),
                        LocationType = "Home",
                        AddressLine = GetString(body, "addressLine", "address")
                    });
                }

                if (role == "PROVIDER")
                {
                    db.ServiceProviders.Add(new ServiceProviderEntity
                    {
                        UserId = userId,
                        ServiceRadiusKm = radius,
                        ServiceId = serviceId
                    });
                }

                await db.SaveChangesAsync();
                await transaction.CommitAsync();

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
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while creating the account."
                });
            }
        }

        // LOGIN
        [HttpPost("login")]
        [HttpPost("/api/my/residents/login")]
        [HttpPost("/api/residents/login")]
        [HttpPost("/api/my/visitors/login")]
        [HttpPost("/api/visitors/login")]
        public async Task<IActionResult> Login([FromBody] JsonElement body)
        {
            try
            {
                string email = GetString(body, "email", "userEmail").Trim();
                string password = GetString(body, "password", "userPassword");

                if (string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    return BadRequest(new
                    {
                        message = "Please enter email and password."
                    });
                }

                // Get user without any demo/master password bypass
                var user = await db.Users
                    .FirstOrDefaultAsync(u => u.UserEmail == email);

                if (user == null)
                {
                    return Unauthorized(new
                    {
                        message = "Invalid email or password."
                    });
                }

                bool passwordValid = false;
                bool needsHashUpgrade = false;

                // Support old plain-text passwords only when exact match
                if (user.UserPassword == password)
                {
                    passwordValid = true;
                    needsHashUpgrade = true;
                }
                else
                {
                    try
                    {
                        var verificationResult =
                            passwordHasher.VerifyHashedPassword(
                                user,
                                user.UserPassword,
                                password
                            );

                        if (verificationResult ==
                            PasswordVerificationResult.Success)
                        {
                            passwordValid = true;
                        }
                        else if (verificationResult ==
                                 PasswordVerificationResult.SuccessRehashNeeded)
                        {
                            passwordValid = true;
                            needsHashUpgrade = true;
                        }
                    }
                    catch (FormatException)
                    {
                        // Invalid/legacy stored hash: reject unless exact
                        // plain-text match was already established above.
                        passwordValid = false;
                    }
                }

                if (!passwordValid)
                {
                    return Unauthorized(new
                    {
                        message = "Invalid email or password."
                    });
                }

                // Automatically upgrade legacy plain-text passwords
                if (needsHashUpgrade)
                {
                    user.UserPassword =
                        passwordHasher.HashPassword(user, password);

                    await db.SaveChangesAsync();
                }

                return Ok(new
                {
                    message = "Login successful",
                    token = "session_active",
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
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while logging in."
                });
            }
        }

        // Read JSON string using supported property names
        private static string GetString(
            JsonElement body,
            params string[] names)
        {
            foreach (var name in names)
            {
                if (body.ValueKind == JsonValueKind.Object &&
                    body.TryGetProperty(name, out var property) &&
                    property.ValueKind == JsonValueKind.String)
                {
                    return property.GetString() ?? "";
                }
            }

            return "";
        }
    }
}
