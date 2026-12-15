
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/residents")]
    public class ResidentNeighboursController : ControllerBase
    {
        private readonly AppDbContext db;

        public ResidentNeighboursController(AppDbContext context)
        {
            db = context;
        }

        [HttpGet("{residentId:int}/neighbours")]
        public async Task<IActionResult> Neighbours(int residentId, int? radiusMeters = null)
        {
            var resident = await db.Users
                .FirstOrDefaultAsync(u => u.UserId == residentId);

            if (resident == null)
            {
                return NotFound("Resident not found");
            }

            var residentAddress = await db.Addresses
                .FirstOrDefaultAsync(a => a.UserId == residentId);

            if (residentAddress == null)
            {
                return NotFound("Resident address not found");
            }

            // Method 1: LINQ JOIN (Short Method)

            var neighbourDetails = await db.Users
                .Where(u => u.Role == "RESIDENT" && u.UserId != residentId)
                .Join(db.Addresses,
                    user => user.UserId,
                    address => address.UserId,
                    (user, address) => new
                    {
                        userId = user.UserId,
                        name = user.UserName,
                        email = user.UserEmail,
                        contact = user.ContactNo,

                        addressId = address.AddressId,
                        latitude = address.Latitude,
                        longitude = address.Longitude,
                        country = address.Country,
                        province = address.Province,
                        city = address.City,
                        area = address.Area,
                        addressLine = address.AddressLine
                    })
                .ToListAsync();

            /*
            // Method 2: FOREACH (Simple Method)

            var neighbours = await db.Users
                .Where(u => u.Role == "RESIDENT" && u.UserId != residentId)
                .ToListAsync();

            var neighbourDetails = new List<object>();

            foreach (var user in neighbours)
            {
                var address = await db.Addresses
                    .FirstOrDefaultAsync(a => a.UserId == user.UserId);

                if (address == null)
                {
                    continue;
                }

                neighbourDetails.Add(new
                {
                    userId = user.UserId,
                    name = user.UserName,
                    email = user.UserEmail,
                    contact = user.ContactNo,

                    addressId = address.AddressId,
                    latitude = address.Latitude,
                    longitude = address.Longitude,
                    country = address.Country,
                    province = address.Province,
                    city = address.City,
                    area = address.Area,
                    addressLine = address.AddressLine
                });
            }
            */

            return Ok(new
            {
                residentId = resident.UserId,
                name = resident.UserName,
                email = resident.UserEmail,
                contact = resident.ContactNo,
                role = resident.Role,

                addressId = residentAddress.AddressId,
                latitude = residentAddress.Latitude,
                longitude = residentAddress.Longitude,
                country = residentAddress.Country,
                province = residentAddress.Province,
                city = residentAddress.City,
                area = residentAddress.Area,
                addressLine = residentAddress.AddressLine,

                totalNeighbours = neighbourDetails.Count,
                neighbours = neighbourDetails
            });
        }
    }
}
