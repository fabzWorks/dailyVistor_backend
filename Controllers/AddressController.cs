// Address ki CRUD aur nearby users ke API routes.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Manages user locations, GPS coordinates (latitude/longitude), and nearby search
    [ApiController]
    [Route("api/[controller]")]
    public partial class AddressController : ControllerBase
    {
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public AddressController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_CREATE
        // User ke liye address create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/address
        public async Task<IActionResult> Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                int addressId = await InsertAddress(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
                return CreatedAtAction(nameof(GetById), new { id = addressId }, new { message = "Address created", addressId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_CREATE

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_ALL
        // Saved addresses list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/address
        public async Task<IActionResult> GetAll()
        {
        try
        {
            var addresses = await _context.Addresses
                .OrderBy(row => row.AddressId)
                .Select(row => new
                {
                    row.AddressId,
                    row.UserId,
                    row.Latitude,
                    row.Longitude,
                    row.Country,
                    row.Province,
                    row.City,
                    row.Area,
                    row.LocationType,
                    row.AddressLine,
                    row.CreatedAt
                })
                .ToListAsync();
            return Ok(addresses);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_ALL

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_BY_ID
        // Address ID se ek address deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/address/{id}
        public async Task<IActionResult> GetById(int id)
        {
        try
        {
            var address = await _context.Addresses
                .Where(row => row.AddressId == id)
                .Select(row => new
                {
                    row.AddressId,
                    row.UserId,
                    row.Latitude,
                    row.Longitude,
                    row.Country,
                    row.Province,
                    row.City,
                    row.Area,
                    row.LocationType,
                    row.AddressLine,
                    row.CreatedAt
                })
                .FirstOrDefaultAsync();
            if (address == null)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(address);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_BY_ID

        // SEARCH ID: PROFILE_LOAD
        // User ID se uske addresses deta hai.
        // Frontend: Resident / Visitor Dashboard, Shared Edit Profile.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/address/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
        try
        {
            var addresses = await _context.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .Select(a => new
                {
                    a.AddressId,
                    a.UserId,
                    a.Latitude,
                    a.Longitude,
                    a.Country,
                    a.Province,
                    a.City,
                    a.Area,
                    a.LocationType,
                    a.AddressLine,
                    a.CreatedAt
                })
                .ToListAsync();
            return Ok(addresses);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: PROFILE_LOAD

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_UPDATE
        // Saved address aur coordinates update karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/address/{id}
        public async Task<IActionResult> Update(int id, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
        try
        {
            var rows = await UpdateAddress(id, latitude, longitude, country, province, city, area, locationType, addressLine);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address updated successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_UPDATE

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_DELETE
        // Address delete karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/address/{id}
        public async Task<IActionResult> Delete(int id)
        {
        try
        {
            var rows = await _context.Addresses.Where(a => a.AddressId == id).ExecuteDeleteAsync();
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address deleted successfully" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_DELETE

        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_NEARBY
        // Current user ki location se qareebi users dhoondta hai. Role aur service filter kar sakta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/address/nearby
        public async Task<IActionResult> GetNearby(int currentUserId, string role = "RESIDENT", string? service = null)
        {
        try
        {
            var list = await GetNearbyUsers(currentUserId, role, service);
            return Ok(list);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_ADDRESS_CONTROLLER_ADDRESS_CONTROLLER_GET_NEARBY

        // User ka naya address save karta hai.
        // Endpoint: Backend helper.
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

        // Address ID se purani location update karta hai.
        // Endpoint: Backend helper.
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
        //    - currentUserId: The user requesting (to exclude self).
        //    - role: 'RESIDENT' or 'PROVIDER'.
        //    - service: Optional specific service filter override.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of users with user_name, contact_no, latitude, longitude, area, ServiceName, ServiceId.
        // Current user ki location se qareebi users dhoondta hai.
        // Endpoint: Backend helper.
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

        // Find the most recent address before choosing whether to update or insert.
        // User ka latest address update karta hai ya naya address banata hai.
        // Endpoint: Backend helper.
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
