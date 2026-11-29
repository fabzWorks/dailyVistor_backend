using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /user  -  user ka account, profile (name, email, address, provider ki details) aur alert radius
    [ApiController]
    [Route("api/my/user")]
    [Route("api/user")]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext db;

        public UserController(AppDbContext context)
        {
            db = context;
        }

        // POST /user?userName=Ali&userEmail=ali@x.com&userPassword=123456&role=RESIDENT
        [HttpPost]
        public IActionResult Create(string userName, string userEmail, string userPassword, string role = "RESIDENT", string? gender = null, string? contactNo = null)
        {
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            try
            {
                if (db.Users.Any(u => u.UserEmail == userEmail))
                {
                    return BadRequest(new { message = "Email already registered." });
                }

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

                int id = user.UserId;
                return CreatedAtAction(nameof(GetById), new { id }, new { message = "User created successfully", userId = id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // PUT /api/my/user/1/password
[HttpPut("{id}/password")]
public IActionResult ChangePassword(int id, [FromBody] ChangePasswordRequest request)
{
    try
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return BadRequest(new { message = "Naya password kam az kam 6 characters ka ho" });
        }

        var user = db.Users
            .Where(u => u.UserId == id)
            .FirstOrDefault();

        if (user == null)
        {
            return NotFound(new { message = "User nahi mila" });
        }

        if (user.UserPassword != request.OldPassword)
        {
            return Unauthorized(new { message = "Purana password galat hai" });
        }

        user.UserPassword = request.NewPassword;
        db.SaveChanges();

        return Ok(new { message = "Password badal diya gaya" });
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}

// Body: { "oldPassword": "...", "newPassword": "..." }
public class ChangePasswordRequest
{
    public string OldPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}

        // GET /user
        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                var users = db.Users
                    .OrderBy(u => u.UserId)
                    .Select(u => new
                    {
                        user_id = u.UserId,
                        user_name = u.UserName,
                        user_email = u.UserEmail,
                        gender = u.Gender,
                        contact_no = u.ContactNo,
                        role = u.Role,
                        alert_radius_meters = u.AlertRadiusMeters,
                        created_at = u.CreatedAt
                    })
                    .ToList();

                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /user/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var user = db.Users
                    .Where(u => u.UserId == id)
                    .Select(u => new
                    {
                        user_id = u.UserId,
                        user_name = u.UserName,
                        user_email = u.UserEmail,
                        gender = u.Gender,
                        contact_no = u.ContactNo,
                        role = u.Role,
                        alert_radius_meters = u.AlertRadiusMeters,
                        created_at = u.CreatedAt
                    })
                    .FirstOrDefault();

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

        // PUT /user/1?userName=Ali&gender=Male&contactNo=0300...
        // Jo cheez nahi bheji (gender, contactNo) wo purani hi rehti hai
        [HttpPut("{id}")]
        public IActionResult Update(int id, string userName, string? gender = null, string? contactNo = null)
        {
            try
            {
                var user = db.Users
                    .Where(u => u.UserId == id)
                    .FirstOrDefault();

                if (user == null)
                {
                    return NotFound(new { message = $"User with ID {id} not found" });
                }

                user.UserName = userName;
                user.Gender = gender ?? user.Gender;
                user.ContactNo = contactNo ?? user.ContactNo;
                db.SaveChanges();

                return Ok(new { message = "User updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /user/1/profile
        // Edit Profile screen ko jo kuch chahiye ek hi call mein: user, address, aur provider ho to
        // radius, service, shifts aur products.
        [HttpGet("{id}/profile")]
        public IActionResult GetFullProfile(int id)
        {
            try
            {
                var user = db.Users
                    .Where(u => u.UserId == id)
                    .Select(u => new
                    {
                        u.UserId,
                        u.UserName,
                        u.UserEmail,
                        u.Gender,
                        u.ContactNo,
                        u.Role
                    })
                    .FirstOrDefault();

                if (user == null)
                {
                    return NotFound(new { message = $"User with ID {id} not found" });
                }

                // Sab se naya address = user ki maujooda location
                var address = db.Addresses
                    .Where(a => a.UserId == id)
                    .OrderByDescending(a => a.AddressId)
                    .Select(a => new
                    {
                        addressId = a.AddressId,
                        latitude = a.Latitude,
                        longitude = a.Longitude,
                        country = a.Country,
                        province = a.Province,
                        city = a.City,
                        area = a.Area,
                        addressLine = a.AddressLine
                    })
                    .FirstOrDefault();

                object? provider = null;
                var shifts = new List<object>();
                var products = new List<object>();

                if (user.Role == "PROVIDER")
                {
                    var p = (from sp in db.ServiceProviders
                             join s in db.Services on sp.ServiceId equals s.ServiceId
                             where sp.UserId == id
                             select new
                             {
                                 ProviderId = sp.ProviderId,
                                 ServiceId = sp.ServiceId,
                                 ServiceName = s.ServiceName,
                                 ServiceRadiusKm = sp.ServiceRadiusKm,
                                 Rating = sp.Rating
                             }).FirstOrDefault();

                    if (p != null)
                    {
                        provider = new
                        {
                            providerId = p.ProviderId,
                            serviceId = p.ServiceId,
                            serviceName = p.ServiceName,
                            serviceRadiusKm = p.ServiceRadiusKm,
                            rating = p.Rating
                        };

                        // Provider ki service ke saare products (Offered = usne price rakhi hai)
                        var catalog = (from pr in db.Products
                                       where pr.ServiceId == p.ServiceId
                                       join pp in db.ProviderPrices.Where(x => x.ProviderId == p.ProviderId)
                                            on pr.ProductId equals pp.ProductId into priceGroup
                                       from pp in priceGroup.DefaultIfEmpty()
                                       orderby pr.ProductId
                                       select new
                                       {
                                           productId = pr.ProductId,
                                           productName = pr.ProductName,
                                           unit = pr.Unit,
                                           language = pr.Language,
                                           offered = pp != null,
                                           price = pp != null ? (decimal?)pp.Price : null
                                       }).ToList();

                        products.AddRange(catalog);

                        // StartTime/EndTime ka text format database mein nahi ho sakta, isliye pehle list banti hai
                        var shiftRows = db.Shifts
                            .Where(s => s.ProviderId == p.ProviderId)
                            .OrderBy(s => s.ShiftId)
                            .Select(s => new { s.ShiftId, s.Label, s.StartTime, s.EndTime, s.Days })
                            .ToList();

                        shifts.AddRange(shiftRows.Select(s => new
                        {
                            shiftId = s.ShiftId,
                            label = s.Label,
                            startTime = s.StartTime.ToString(@"hh\:mm"),
                            endTime = s.EndTime.ToString(@"hh\:mm"),
                            days = s.Days
                        }));
                    }
                }

                return Ok(new
                {
                    userId = user.UserId,
                    name = user.UserName,
                    email = user.UserEmail,
                    gender = user.Gender,
                    contactNo = user.ContactNo,
                    role = user.Role,
                    address,
                    provider,
                    shifts,
                    products
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /user/1/profile?userName=Ali&city=Rawalpindi&latitude=33.6&longitude=73.0
        // Sirf userName zaroori hai, jo cheez nahi bheji wo purani hi rehti hai.
        // User, Address aur ServiceProvider teeno tables ek saath update hote hain.
        [HttpPut("{id}/profile")]
        public IActionResult UpdateFullProfile(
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
            int? serviceRadiusKm = null)
        {
            try
            {
                // ---- 1. Pehle sab check karo, taake galat value se aadha profile save na ho ----
                if (string.IsNullOrWhiteSpace(userName))
                {
                    return BadRequest(new { message = "Name is required." });
                }

                var user = db.Users
                    .Where(u => u.UserId == id)
                    .FirstOrDefault();

                if (user == null)
                {
                    return NotFound(new { message = $"User with ID {id} not found" });
                }

                if (string.IsNullOrWhiteSpace(userEmail))
                {
                    userEmail = null;                       // nahi bheji -> purani email
                }
                else
                {
                    userEmail = userEmail.Trim();
                    string newEmail = userEmail;

                    bool taken = db.Users.Any(u => u.UserEmail == newEmail && u.UserId != id);
                    if (taken)
                    {
                        return BadRequest(new { message = "Email already registered." });
                    }
                }

                if (string.IsNullOrEmpty(userPassword))
                {
                    userPassword = null;                    // nahi bheja -> purana password
                }
                else if (userPassword.Length < 6)
                {
                    return BadRequest(new { message = "Password must be at least 6 characters." });
                }

                if (serviceRadiusKm.HasValue && (serviceRadiusKm.Value < 1 || serviceRadiusKm.Value > 100))
                {
                    return BadRequest(new { message = "Service radius must be between 1 and 100 km." });
                }

                // Service (doodh / kachra / akhbar) sign-up par tay hoti hai, profile se badal nahi sakti
                var provider = db.ServiceProviders.Where(sp => sp.UserId == id).FirstOrDefault();

                if (serviceId.HasValue && provider != null && serviceId.Value != provider.ServiceId)
                {
                    return BadRequest(new { message = "The service of a provider can not be changed." });
                }

                // ---- 2. User table ----
                user.UserName = userName.Trim();
                user.UserEmail = userEmail ?? user.UserEmail;
                user.UserPassword = userPassword ?? user.UserPassword;
                user.Gender = gender ?? user.Gender;
                user.ContactNo = contactNo ?? user.ContactNo;

                // ---- 3. Address (map location). Jo nahi bheja wo purani value se ----
                bool addressSent = latitude.HasValue || longitude.HasValue
                    || !string.IsNullOrWhiteSpace(area) || !string.IsNullOrWhiteSpace(addressLine) || !string.IsNullOrWhiteSpace(city);

                if (addressSent)
                {
                    var old = Helpers.LatestAddress(db, id);

                    decimal lat = latitude ?? (old != null ? old.Latitude : 33.65411671m);
                    decimal lng = longitude ?? (old != null ? old.Longitude : 73.08904356m);

                    string? newCountry = country ?? old?.Country ?? "Pakistan";
                    string? newProvince = province ?? old?.Province ?? "Punjab";
                    string? newCity = city ?? old?.City ?? "Islamabad";
                    string? newArea = area ?? old?.Area ?? "Islamabad";
                    string? newLine = addressLine ?? old?.AddressLine ?? area;

                    if (old != null)
                    {
                        old.Latitude = lat;
                        old.Longitude = lng;
                        old.Country = newCountry;
                        old.Province = newProvince;
                        old.City = newCity;
                        old.Area = newArea;
                        old.LocationType = "Home";
                        old.AddressLine = newLine;
                    }
                    else
                    {
                        db.Addresses.Add(new AddressEntity
                        {
                            UserId = id,
                            Latitude = lat,
                            Longitude = lng,
                            Country = newCountry,
                            Province = newProvince,
                            City = newCity,
                            Area = newArea,
                            LocationType = "Home",
                            AddressLine = newLine
                        });
                    }
                }

                // ---- 4. ServiceProvider: sirf radius badal sakta hai ----
                if (provider != null && serviceRadiusKm.HasValue)
                {
                    provider.ServiceRadiusKm = serviceRadiusKm.Value;
                }

                db.SaveChanges();

                var latest = Helpers.LatestAddress(db, id);

                return Ok(new
                {
                    message = "Profile updated successfully!",
                    user = ToJson(user),
                    address = latest == null ? null : new
                    {
                        AddressId = latest.AddressId,
                        UserId = latest.UserId,
                        Latitude = latest.Latitude,
                        Longitude = latest.Longitude,
                        Country = latest.Country,
                        Province = latest.Province,
                        City = latest.City,
                        Area = latest.Area,
                        LocationType = latest.LocationType,
                        AddressLine = latest.AddressLine,
                        CreatedAt = latest.CreatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /user/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var user = db.Users
                    .Where(u => u.UserId == id)
                    .FirstOrDefault();

                if (user == null)
                {
                    return NotFound(new { message = $"User with ID {id} not found" });
                }

                db.Users.Remove(user);
                db.SaveChanges();

                return Ok(new { message = "User deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /user/1/radius?meters=200   -> resident ko kitni door se alert aaye
        [HttpPut("{id}/radius")]
        public IActionResult UpdateRadius(int id, int meters)
        {
            try
            {
                var user = db.Users
                    .Where(u => u.UserId == id)
                    .FirstOrDefault();

                if (user != null)
                {
                    user.AlertRadiusMeters = meters;
                    db.SaveChanges();
                }

                return Ok(new { message = "Alert radius updated successfully", radiusMeters = meters });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // Frontend ko wohi naam (user_id, user_name ...) chahiye jo pehle database se aate the.
        // Password kabhi nahi bheja jata.
        private static object ToJson(UserEntity u)
        {
            return new
            {
                user_id = u.UserId,
                user_name = u.UserName,
                user_email = u.UserEmail,
                gender = u.Gender,
                contact_no = u.ContactNo,
                role = u.Role,
                alert_radius_meters = u.AlertRadiusMeters,
                created_at = u.CreatedAt
            };
        }
    }
}

