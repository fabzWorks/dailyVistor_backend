// Address ki CRUD aur nearby users ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: AddressController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 📍 ADDRESS CONTROLLER (/api/address)
    // Manages user locations, GPS coordinates (latitude/longitude), and nearby search
    [ApiController]
    [Route("api/[controller]")]
    // addresscontroller class ka name hai
    public partial class AddressController : ControllerBase
    {
// ye aik constructor bna hau hai
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER
        private readonly AppDbContext _context;

        public AddressController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER

        // 📌 ENDPOINT 1: Save a new address with GPS coordinates
        // 🔗 ROUTE: POST /api/address
        // 📥 INPUTS: userId, latitude, longitude, area, addressLine
        // 💾 DATABASE: INSERT into Address table
        // 📤 OUTPUT: Created addressId
        // 📱 USED IN SCREEN: Register Screen (RegisterView) & Change Location (LocationPickerView)
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_CREATE
        [HttpPost]
        public async Task<IActionResult> Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                int addressId = await InsertAddress(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
                return CreatedAtAction(nameof(GetById), new { id = addressId }, new { message = "Address created", addressId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_CREATE

        // 📌 ENDPOINT 2: Get all addresses in the system
        // 🔗 ROUTE: GET /api/address
        // 📥 INPUTS: None
        // 💾 DATABASE: SELECT * FROM Address
        // 📤 OUTPUT: List of all address records
        // 📱 USED IN SCREEN: Nearby Residents & Providers Discovery (ResidentProfileView, VisitorProfileView)
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_ALL
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var addresses = await _context.Addresses.ToListAsync();
            return Ok(addresses);
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_ALL

        // 📌 ENDPOINT 3: Get single address by its ID
        // 🔗 ROUTE: GET /api/address/{id}
        // 📥 INPUTS: id (address_id)
        // 💾 DATABASE: SELECT FROM Address WHERE address_id = @id
        // 📤 OUTPUT: Address object or 404
        // 📱 USED IN SCREEN: Resident Profile & Visitor Map Screen (ResidentProfileView, VisitorMapView)
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_BY_ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var address = await _context.Addresses.FirstOrDefaultAsync(a => a.AddressId == id);
            if (address == null)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(address);
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_BY_ID

        // 📌 ENDPOINT 4: Get all addresses belonging to a specific user
        // 🔗 ROUTE: GET /api/address/user/{userId}
        // 📥 INPUTS: userId
        // 💾 DATABASE: SELECT FROM Address WHERE user_id = @userId
        // 📤 OUTPUT: List of addresses for this user
        // 📱 USED IN SCREEN: Login / Home / Profile / Map Screens (ResidentHomeView, VisitorHomeView, VisitorMapView)
        // SEARCH ID: PROFILE_LOAD
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var addresses = await _context.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .ToListAsync();
            return Ok(addresses);
        }
        // SEARCH ID: PROFILE_LOAD

        // 📌 ENDPOINT 5: Update an existing address
        // 🔗 ROUTE: PUT /api/address/{id}
        // 📥 INPUTS: id, latitude, longitude, area, addressLine
        // 💾 DATABASE: UPDATE Address
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Change Location & Edit Profile (ResidentProfileView, VisitorProfileView, LocationPickerView)
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_UPDATE
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            var rows = await UpdateAddress(id, latitude, longitude, country, province, city, area, locationType, addressLine);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address updated successfully" });
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_UPDATE

        // 📌 ENDPOINT 6: Delete an address
        // 🔗 ROUTE: DELETE /api/address/{id}
        // 📥 INPUTS: id
        // 💾 DATABASE: DELETE FROM Address WHERE address_id = @id
        // 📤 OUTPUT: Success message
        // 📱 USED IN SCREEN: Admin / Address Management
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_DELETE
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _context.Addresses.Where(a => a.AddressId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address deleted successfully" });
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_DELETE

        // 📌 ENDPOINT 7: Get nearby candidates for alternates or neighbours
        // 🔗 ROUTE: GET /api/address/nearby?currentUserId=1&role=PROVIDER&service=Milkman
        // 📥 INPUTS: currentUserId, role ('RESIDENT' or 'PROVIDER'), service (optional)
        // 💾 DATABASE: SELECT users with coordinates and area matching criteria
        // 📤 OUTPUT: List of nearby users with names, contacts, and coordinates
        // 📱 USED IN SCREEN: Add Neighbor & Find Nearby Co-workers (ResidentProfileView, VisitorProfileView)
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_NEARBY
        [HttpGet("nearby")]
        public async Task<IActionResult> GetNearby(int currentUserId, string role = "RESIDENT", string? service = null)
        {
            var list = await GetNearbyUsers(currentUserId, role, service);
            return Ok(list);
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_NEARBY

        // 📱 USED IN SCREEN: Register Screen (RegisterView) & Change Location (LocationPickerView)
        internal async Task<int> InsertAddress(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = null, string? addressLine = null)
        {
            var address = new Address
            {
                UserId = userId, Latitude = latitude, Longitude = longitude,
                Country = country, Province = province, City = city, Area = area,
                LocationType = locationType, AddressLine = addressLine
            };
            _context.Addresses.Add(address);
            await _context.SaveChangesAsync();
            return address.AddressId;
        }

        // 📱 USED IN SCREEN: Change Location & Edit Profile (ResidentProfileView, VisitorProfileView)
        private async Task<int> UpdateAddress(int addressId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = null, string? addressLine = null)
        {
            return await _context.Addresses.Where(a => a.AddressId == addressId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.Latitude, latitude)
                    .SetProperty(a => a.Longitude, longitude)
                    .SetProperty(a => a.Country, country)
                    .SetProperty(a => a.Province, province)
                    .SetProperty(a => a.City, city)
                    .SetProperty(a => a.Area, area)
                    .SetProperty(a => a.LocationType, locationType)
                    .SetProperty(a => a.AddressLine, addressLine));
        }

        // 📌 WHAT THIS FUNCTION DOES: Gets nearby users with their coordinates and area.
        //    For PROVIDER role: Filters candidates strictly to match the caller's service type
        //    (e.g., Milkman only sees Milkman, Newspaper Boy only sees Newspaper Boy).
        // 📥 INPUTS / PARAMETERS:
        //    - currentUserId: The user requesting (to exclude self).
        //    - role: 'RESIDENT' or 'PROVIDER'.
        //    - service: Optional specific service filter override.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of users with user_name, contact_no, latitude, longitude, area, ServiceName, ServiceId.
        // 📱 USED IN SCREEN: Add Neighbor & Find Nearby Co-workers (ResidentProfileView, VisitorProfileView)
        private async Task<IEnumerable<dynamic>> GetNearbyUsers(int currentUserId, string role, string? service = null)
        {
            var nearbyUsers =
                from user in _context.Users
                join address in _context.Addresses on user.UserId equals address.UserId
                where user.UserId != currentUserId && user.Role == role
                select new { User = user, Address = address };

            if (!role.Equals("PROVIDER", StringComparison.OrdinalIgnoreCase))
            {
                return await nearbyUsers.Select(row => new
                {
                    row.User.UserId, row.User.UserName, row.User.ContactNo, row.User.Role, row.User.UserImage,
                    row.Address.Latitude, row.Address.Longitude, row.Address.Area, row.Address.AddressLine,
                    ServiceName = (string?)null, ServiceId = (int?)null
                }).ToListAsync();
            }

            string? search = service == null ? null : "%" + service.ToLowerInvariant() + "%";
            var currentProviders = _context.ServiceProviders.Where(p => p.UserId == currentUserId);
            var colleagues =
                from row in nearbyUsers
                join candidate in _context.ServiceProviders on row.User.UserId equals candidate.UserId
                join candidateService in _context.Services on candidate.ServiceId equals candidateService.ServiceId
                from currentProvider in currentProviders.DefaultIfEmpty()
                join current in _context.Services on currentProvider.ServiceId equals current.ServiceId into currentServices
                from currentService in currentServices.DefaultIfEmpty()
                let candidateName = candidateService.Service.ToLower()
                let currentName = currentService.Service.ToLower()
                where candidate.ServiceId == currentProvider.ServiceId
                    || (search != null && EF.Functions.Like(candidateName, search))
                    || (EF.Functions.Like(currentName, "%milk%") && EF.Functions.Like(candidateName, "%milk%"))
                    || (EF.Functions.Like(currentName, "%news%") && EF.Functions.Like(candidateName, "%news%"))
                    || (EF.Functions.Like(currentName, "%garb%") && EF.Functions.Like(candidateName, "%garb%"))
                select new
                {
                    row.User.UserId, row.User.UserName, row.User.ContactNo, row.User.Role, row.User.UserImage,
                    row.Address.Latitude, row.Address.Longitude, row.Address.Area, row.Address.AddressLine,
                    ServiceName = candidateService.Service, candidateService.ServiceId
                };

            return await colleagues.ToListAsync();
        }

        // 📱 USED IN SCREEN: Edit Profile & Change Location (RegisterView, ResidentProfileView, VisitorProfileView)
        // Find the most recent address before choosing whether to update or insert.
        internal async Task<int> UpsertUserAddress(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            var existingId = await _context.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .Select(a => (int?)a.AddressId)
                .FirstOrDefaultAsync();
            if (existingId.HasValue && existingId.Value > 0)
            {
                return await UpdateAddress(existingId.Value, latitude, longitude, country, province, city, area, locationType, addressLine);
            }
            else
            {
                return await InsertAddress(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
            }
        }
    }
}
