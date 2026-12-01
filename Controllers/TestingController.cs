using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/testing")]
    public class TestingController : ControllerBase
    {
        private readonly AppDbContext db;

        public TestingController(AppDbContext context)
        {
            db = context;
        }
         // Endpoint: POST /api/testing
        // (Ya agar [HttpPost("create-address")] likhein to: POST /api/testing/create-address)
        [HttpPost("create-address")]
        public async Task<IActionResult> Create([FromBody] CreateAddressRequest request)
        {
            try
            {
                var newAddress = new AddressEntity
                {
                    UserId = request.UserId,
                    Latitude = request.Latitude,
                    Longitude = request.Longitude,
                    Country = request.Country,
                    Province = request.Province,
                    City = request.City,
                    Area = request.Area,
                    LocationType = request.LocationType ?? "Home",
                    AddressLine = request.AddressLine
                };

                db.Addresses.Add(newAddress);
                await db.SaveChangesAsync();

                return Ok(new 
                { 
                    message = "Address created", 
                    addressId = newAddress.AddressId 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }

        // 1. GET ALL - FROM + SELECT
        // GET: api/testing/all
        [HttpGet("all")]
        public IActionResult GetAll()
        {
            var result = (
                from a in db.Addresses
                select a
            ).ToList();

            return Ok(result);
        }  



        // 2. GET BY ID - WHERE + FIRSTORDEFAULT
        // GET: api/testing/by-id/1
        [HttpGet("by-id/{id}")]
        public IActionResult GetById(int id)
        {
            var result = (
                from a in db.Addresses
                where a.AddressId == id
                select a
            ).FirstOrDefault();

            if (result == null)
                return NotFound("Address not found");

            return Ok(result);
        }


        // 3. WHERE - FILTER BY CITY
        // GET: api/testing/city/Islamabad
        [HttpGet("city/{city}")]
        public IActionResult GetByCity(string city)
        {
            var result = (
                from a in db.Addresses
                where a.City == city
                select a
            ).ToList();

            return Ok(result);
        }


        // 4. ORDERBY - ASCENDING
        // GET: api/testing/order-asc
        [HttpGet("order-asc")]
        public IActionResult GetAscending()
        {
            var result = (
                from a in db.Addresses
                orderby a.AddressId
                select a
            ).ToList();

            return Ok(result);
        }


        // 5. ORDERBY DESCENDING
        // GET: api/testing/order-desc
        [HttpGet("order-desc")]
        public IActionResult GetDescending()
        {
            var result = (
                from a in db.Addresses
                orderby a.AddressId descending
                select a
            ).ToList();

            return Ok(result);
        }


        // 6. SELECT - SPECIFIC COLUMNS
        // GET: api/testing/select
        [HttpGet("select")]
        public IActionResult GetSelectedColumns()
        {
            var result = (
                from a in db.Addresses
                select new
                {
                    a.AddressId,
                    a.UserId,
                    a.City,
                    a.Area
                }
            ).ToList();

            return Ok(result);
        }


        // 7. JOIN - USERS + ADDRESSES
        // GET: api/testing/join
        [HttpGet("join")]
        public IActionResult GetUsersWithAddresses()
        {
            var result = (
                from u in db.Users
                join a in db.Addresses
                    on u.UserId equals a.UserId

                select new
                {
                    u.UserId,
                    u.UserName,
                    a.AddressId,
                    a.City,
                    a.Area
                }
            ).ToList();

            return Ok(result);
        }


        // 8. GROUP BY - CITY
        // GET: api/testing/group-by-city
        [HttpGet("group-by-city")]
        public IActionResult GroupByCity()
        {
            var result = (
                from a in db.Addresses
                group a by a.City into cityGroup

                select new
                {
                    City = cityGroup.Key,
                    TotalAddresses = cityGroup.Count()
                }
            ).ToList();

            return Ok(result);
        }


        // 9. DISTINCT - UNIQUE CITIES
        // GET: api/testing/distinct
        [HttpGet("distinct")]
        public IActionResult GetDistinctCities()
        {
            var result = (
                from a in db.Addresses
                select a.City
            ).Distinct().ToList();

            return Ok(result);
        }


        // 10. COUNT - TOTAL ADDRESSES
        // GET: api/testing/count
        [HttpGet("count")]
        public IActionResult GetCount()
        {
            var result = (
                from a in db.Addresses
                select a
            ).Count();

            return Ok(new { TotalAddresses = result });
        }


        // 11. ANY - CHECK RECORD EXISTS
        // GET: api/testing/exists/1
        [HttpGet("exists/{id}")]
        public IActionResult CheckExists(int id)
        {
            var result = (
                from a in db.Addresses
                where a.AddressId == id
                select a
            ).Any();

            return Ok(new { Exists = result });
        }


        // 12. SUM - SUM OF LATITUDES
        // GET: api/testing/sum-latitude
        [HttpGet("sum-latitude")]
        public IActionResult GetSumLatitude()
        {
            var result = (
                from a in db.Addresses
                select (double?)a.Latitude
            ).Sum() ?? 0;

            return Ok(new { TotalLatitude = result });
        }


        // 13. MIN - MINIMUM LATITUDE
        // GET: api/testing/min-latitude
        [HttpGet("min-latitude")]
        public IActionResult GetMinLatitude()
        {
            var result = (
                from a in db.Addresses
                select (double?)a.Latitude
            ).Min();

            return Ok(new { MinimumLatitude = result });
        }


        // 14. MAX - MAXIMUM LATITUDE
        // GET: api/testing/max-latitude
        [HttpGet("max-latitude")]
        public IActionResult GetMaxLatitude()
        {
            var result = (
                from a in db.Addresses
                select (double?)a.Latitude
            ).Max();

            return Ok(new { MaximumLatitude = result });
        }


        // 15. AVERAGE - AVERAGE LATITUDE
        // GET: api/testing/average-latitude
        [HttpGet("average-latitude")]
        public IActionResult GetAverageLatitude()
        {
            var result = (
                from a in db.Addresses
                select (double?)a.Latitude
            ).Average();

            return Ok(new { AverageLatitude = result });
        }
    }
}