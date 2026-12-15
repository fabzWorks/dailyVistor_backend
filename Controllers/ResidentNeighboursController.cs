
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
        public async Task<IActionResult> GetNeighbours(int residentId, int? radiusMeters = null)
        {
            var resident = await db.Users
                .FirstOrDefaultAsync(u => u.UserId == residentId && u.Role == "RESIDENT");

            if (resident == null)
                return NotFound("Resident not found");

            var home = await db.Addresses
                .Where(a => a.UserId == residentId)
                .OrderByDescending(a => a.AddressId)
                .FirstOrDefaultAsync();

            if (home == null)
                return NotFound("Address not found");

            int radius = radiusMeters ?? resident.AlertRadiusMeters;

            var users = await db.Users
                .Where(u => u.Role == "RESIDENT" && u.UserId != residentId)
                .ToListAsync();

            var neighbours = new List<object>();

            foreach (var user in users)
            {
                var address = await db.Addresses
                    .Where(a => a.UserId == user.UserId)
                    .OrderByDescending(a => a.AddressId)
                    .FirstOrDefaultAsync();

                if (address == null) continue;

                double distance = CalculateDistance(
                    (double)home.Latitude, (double)home.Longitude,
                    (double)address.Latitude, (double)address.Longitude);

                if (distance <= radius)
                {
                    neighbours.Add(new
                    {
                        user.UserId,
                        user.UserName,
                        user.ContactNo,
                        address.Latitude,
                        address.Longitude,
                        DistanceMeters = Math.Round(distance, 2)
                    });
                }
            }

            return Ok(new
            {
                residentId,
                residentName = resident.UserName,
                radiusMeters = radius,
                totalNeighbours = neighbours.Count,
                neighbours
            });
        }

        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) *
                Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}
