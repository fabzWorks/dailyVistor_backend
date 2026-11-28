using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly UserRepository _userRepo;

        public UserController(UserRepository userRepo)
        {
            _userRepo = userRepo;
        }

        [HttpPost]
        public async Task<IActionResult> Create(string userName, string userEmail, string userPassword, string role = "RESIDENT", string? gender = null, string? contactNo = null)
        {
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            var existingUser = await _userRepo.GetUserByEmail(userEmail);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            int id = await _userRepo.CreateUser(userName, userEmail, userPassword, role, gender, contactNo);
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "User created successfully", userId = id });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _userRepo.GetAllUsers();
            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _userRepo.GetUserById(id);
            if (user == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(user);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string userName, string? gender = null, string? contactNo = null)
        {
            var rows = await _userRepo.UpdateUser(id, userName, null, null, gender, contactNo);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User updated successfully" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns EVERYTHING the Edit Profile screen needs in one call:
        //    the user (name, email, phone, gender), the saved address / map location and,
        //    for a PROVIDER, the service radius, service and all shifts (with their days).
        // 🔗 ROUTE: GET /api/user/{id}/profile
        // 📤 RETURNS: { userId, name, email, gender, contactNo, role, address, provider, shifts }
        // ========================================================================
        [HttpGet("{id}/profile")]
        public async Task<IActionResult> GetFullProfile(
            int id,
            [FromServices] AddressRepository addressRepo,
            [FromServices] ServiceProviderRepository providerRepo,
            [FromServices] ShiftRepository shiftRepo)
        {
            var user = await _userRepo.GetUserById(id);
            if (user == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }

            // newest saved address = the user's current location
            object? address = null;
            dynamic? addr = (await addressRepo.GetByUserId(id)).FirstOrDefault();
            if (addr != null)
            {
                address = new
                {
                    addressId = (int)addr.AddressId,
                    latitude = (decimal)addr.Latitude,
                    longitude = (decimal)addr.Longitude,
                    country = (string?)addr.Country,
                    province = (string?)addr.Province,
                    city = (string?)addr.City,
                    area = (string?)addr.Area,
                    addressLine = (string?)addr.AddressLine
                };
            }

            object? provider = null;
            var shifts = new List<object>();
            var products = new List<object>();
            if ((string)user.role == "PROVIDER")
            {
                dynamic? p = await providerRepo.GetByUserId(id);
                if (p != null)
                {
                    int providerId = (int)p.ProviderId;
                    provider = new
                    {
                        providerId,
                        serviceId = (int)p.ServiceId,
                        serviceName = (string)p.ServiceName,
                        serviceRadiusKm = (int)p.ServiceRadiusKm,
                        rating = Convert.ToDecimal(p.Rating)
                    };

                    foreach (var pr in await providerRepo.GetProductCatalog(providerId))
                    {
                        products.Add(new
                        {
                            productId = (int)pr.ProductId,
                            productName = (string)pr.ProductName,
                            unit = (string)pr.Unit,
                            language = (string?)pr.Language,
                            offered = Convert.ToInt32(pr.Offered) == 1,
                            price = pr.Price == null ? (decimal?)null : Convert.ToDecimal(pr.Price)
                        });
                    }

                    foreach (var s in await shiftRepo.GetByProviderId(providerId))
                    {
                        shifts.Add(new
                        {
                            shiftId = (int)s.ShiftId,
                            label = (string?)s.Label,
                            startTime = ((TimeSpan)s.StartTime).ToString(@"hh\:mm"),
                            endTime = ((TimeSpan)s.EndTime).ToString(@"hh\:mm"),
                            days = (string)s.Days
                        });
                    }
                }
            }

            return Ok(new
            {
                userId = (int)user.user_id,
                name = (string)user.user_name,
                email = (string)user.user_email,
                gender = (string?)user.gender,
                contactNo = (string?)user.contact_no,
                role = (string)user.role,
                address,
                provider,
                shifts,
                products
            });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Updates user profile, address, and provider details.
        // 🔗 ROUTE: PUT /api/user/{id}/profile
        // 📥 INPUTS: userName, userEmail, userPassword, gender, contactNo, addressLine, city, area, latitude, longitude, serviceId, serviceRadiusKm.
        //            Everything except userName is optional: what is NOT sent stays as it was.
        // 💾 SAVES: Updates User, Address, and ServiceProvider tables in MySQL.
        // 📤 RETURNS: Updated user and success message.
        // ========================================================================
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
            [FromServices] AddressRepository? addressRepo = null,
            [FromServices] ServiceProviderRepository? providerRepo = null)
        {
            // ---- 1. Check everything BEFORE saving anything (so a bad value never saves half the profile) ----
            if (string.IsNullOrWhiteSpace(userName))
            {
                return BadRequest(new { message = "Name is required." });
            }

            var current = await _userRepo.GetUserById(id);
            if (current == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }

            if (string.IsNullOrWhiteSpace(userEmail))
            {
                userEmail = null;                       // not sent -> keep the old email
            }
            else
            {
                userEmail = userEmail.Trim();
                var sameEmail = await _userRepo.GetUserByEmail(userEmail);
                if (sameEmail != null && (int)sameEmail.user_id != id)
                {
                    return BadRequest(new { message = "Email already registered." });
                }
            }

            if (string.IsNullOrEmpty(userPassword))
            {
                userPassword = null;                    // not sent -> keep the old password
            }
            else if (userPassword.Length < 6)
            {
                return BadRequest(new { message = "Password must be at least 6 characters." });
            }

            if (serviceRadiusKm.HasValue && (serviceRadiusKm.Value < 1 || serviceRadiusKm.Value > 100))
            {
                return BadRequest(new { message = "Service radius must be between 1 and 100 km." });
            }

            // The service (milk / garbage / newspaper) is fixed at sign-up and can not be changed from the profile.
            if (serviceId.HasValue && providerRepo != null)
            {
                dynamic? existing = await providerRepo.GetByUserId(id);
                if (existing != null && serviceId.Value != (int)existing.ServiceId)
                {
                    return BadRequest(new { message = "The service of a provider can not be changed." });
                }
            }

            // ---- 2. Update User table ----
            await _userRepo.UpdateUser(id, userName.Trim(), userEmail, userPassword, gender, contactNo);

            // ---- 3. Update Address (the map location). Anything not sent keeps its old value. ----
            if (addressRepo != null && (latitude.HasValue || longitude.HasValue
                || !string.IsNullOrWhiteSpace(area) || !string.IsNullOrWhiteSpace(addressLine) || !string.IsNullOrWhiteSpace(city)))
            {
                dynamic? old = (await addressRepo.GetByUserId(id)).FirstOrDefault();
                decimal lat = latitude ?? (old != null ? (decimal)old.Latitude : 33.65411671m);
                decimal lng = longitude ?? (old != null ? (decimal)old.Longitude : 73.08904356m);
                string? oldCountry = old != null ? (string?)old.Country : null;
                string? oldProvince = old != null ? (string?)old.Province : null;
                string? oldCity = old != null ? (string?)old.City : null;
                string? oldArea = old != null ? (string?)old.Area : null;
                string? oldLine = old != null ? (string?)old.AddressLine : null;

                await addressRepo.UpsertUserAddress(
                    id,
                    lat,
                    lng,
                    country ?? oldCountry ?? "Pakistan",
                    province ?? oldProvince ?? "Punjab",
                    city ?? oldCity ?? "Islamabad",
                    area ?? oldArea ?? "Islamabad",
                    "Home",
                    addressLine ?? oldLine ?? area
                );
            }

            // ---- 4. Update ServiceProvider. Only the sent value changes; the other one is kept. ----
            if (providerRepo != null && (serviceId.HasValue || serviceRadiusKm.HasValue))
            {
                dynamic? provider = await providerRepo.GetByUserId(id);
                if (provider != null)
                {
                    int radius = serviceRadiusKm ?? (int)provider.ServiceRadiusKm;
                    int sId = (int)provider.ServiceId;          // never changes
                    await providerRepo.Update(id, radius, sId);
                }
            }

            var updatedUser = await _userRepo.GetUserById(id);
            var updatedAddresses = addressRepo != null ? await addressRepo.GetByUserId(id) : null;

            return Ok(new
            {
                message = "Profile updated successfully!",
                user = updatedUser,
                address = updatedAddresses != null ? ((IEnumerable<dynamic>)updatedAddresses).FirstOrDefault() : null
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _userRepo.DeleteUser(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User deleted successfully" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Updates the resident proximity alert radius.
        // 🔗 ROUTE: PUT /api/user/{id}/radius?meters=200
        // 📥 INPUTS: id, meters.
        // 💾 SAVES: Updates alert_radius_meters in User table.
        // 📤 RETURNS: Success message and new radius.
        // ========================================================================
        [HttpPut("{id}/radius")]
        public async Task<IActionResult> UpdateRadius(int id, int meters)
        {
            await _userRepo.UpdateAlertRadius(id, meters);
            return Ok(new { message = "Alert radius updated successfully", radiusMeters = meters });
        }
    }
}
