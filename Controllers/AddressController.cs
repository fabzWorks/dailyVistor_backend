using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /address  -  user ki location (latitude / longitude / shehar / area)
    [ApiController]
    [Route("api/my/address")]
    [Route("api/address")]
    public class AddressController : ControllerBase
    {
        private readonly AppDbContext db;

        public AddressController(AppDbContext context)
        {
            db = context;
        }

        // POST /address?userId=1&latitude=33.68&longitude=73.04&city=Rawalpindi...
        [HttpPost]
        public IActionResult Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                var address = new AddressEntity
                {
                    UserId = userId,
                    Latitude = latitude,
                    Longitude = longitude,
                    Country = country,
                    Province = province,
                    City = city,
                    Area = area,
                    LocationType = locationType,
                    AddressLine = addressLine
                };

                db.Addresses.Add(address);
                db.SaveChanges();

                int addressId = address.AddressId;
                return CreatedAtAction(nameof(GetById), new { id = addressId }, new { message = "Address created", addressId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /address
        [HttpGet]
        public IActionResult GetAll()
        {
            try
            {
                var addresses = db.Addresses
                    .OrderBy(a => a.AddressId)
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
                    .ToList();

                return Ok(addresses);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /address/1
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            try
            {
                var address = db.Addresses
                    .Where(a => a.AddressId == id)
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
                    .FirstOrDefault();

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

        // GET /address/user/1   -> user ke saare addresses, naya sab se pehle
        [HttpGet("user/{userId}")]
        public IActionResult GetByUserId(int userId)
        {
            try
            {
                var addresses = db.Addresses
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
                    .ToList();

                return Ok(addresses);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /address/1?latitude=...&longitude=...
        [HttpPut("{id}")]
        public IActionResult Update(int id, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                var address = db.Addresses
                    .Where(a => a.AddressId == id)
                    .FirstOrDefault();

                if (address == null)
                {
                    return NotFound(new { message = $"Address with ID {id} not found" });
                }

                address.Latitude = latitude;
                address.Longitude = longitude;
                address.Country = country;
                address.Province = province;
                address.City = city;
                address.Area = area;
                address.LocationType = locationType;
                address.AddressLine = addressLine;
                db.SaveChanges();

                return Ok(new { message = "Address updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE /address/1
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var address = db.Addresses
                    .Where(a => a.AddressId == id)
                    .FirstOrDefault();

                if (address == null)
                {
                    return NotFound(new { message = $"Address with ID {id} not found" });
                }

                db.Addresses.Remove(address);
                db.SaveChanges();

                return Ok(new { message = "Address deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /address/nearby?currentUserId=1&role=RESIDENT   -> doosre users (role ke hisaab se) unki location ke saath
        [HttpGet("nearby")]
        public IActionResult GetNearby(int currentUserId, string role = "RESIDENT")
        {
            try
            {
                // User aur Address ko user_id se jodo (SQL ka JOIN)
                var list = (from u in db.Users
                            join a in db.Addresses on u.UserId equals a.UserId
                            where u.UserId != currentUserId && u.Role == role
                            select new
                            {
                                UserId = u.UserId,
                                UserName = u.UserName,
                                ContactNo = u.ContactNo,
                                Role = u.Role,
                                Latitude = a.Latitude,
                                Longitude = a.Longitude,
                                Area = a.Area,
                                AddressLine = a.AddressLine
                            }).ToList();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

    }
}

