using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TestController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Get() => Ok("API is working fine 🚀");

        // GET: api/test/userdeliveries/5
        [HttpGet("userdeliveries/{id}")]
        public async Task<IActionResult> GetUserDeliveries(int id)
        {
            try
            {
                var user = await _context.Users
                    .Where(u => u.UserId == id)
                    .Select(u => new
                    {
                        
                        usershi = _context.Addresses
                            .Where(x => x.UserId == u.UserId)
                            .Select(a => a.AddressLine)
                            .FirstOrDefault(),
                        userServices = _context.ServiceProviders
                            .Where(s => s.ProviderId == u.UserId)
                            .Select(s => new 
                            {   s.ServiceId,
                                s.ServiceRadiusKm 
                            })
                            .ToList()
                    })
                    .FirstOrDefaultAsync();

                if (user == null)
                    return NotFound("User not found");

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        
        [HttpGet("visitorCustomer/{id}")]
        public async Task<IActionResult> GetVisitorCustomer(int id)
        {
            try
            {
                var user = await _context.Users
                    .Where(u => u.UserId == id)
                    .Select(u => new
                    {
                        visitorName=u.UserName,
                        
                        usersubscription = _context.Subscriptions
                            .Where(x => x.ProviderId == u.UserId) 
                             
                            .Select(a => new 
                            {   a.ResidentId,
                                residentName=_context.Users.Where(r=>r.UserId==a.ResidentId).Select(x=>x.UserName).FirstOrDefault(),
                                residentAddress=_context.Addresses.Where(r=>r.UserId==a.ResidentId).Select(x=>x.AddressLine).FirstOrDefault(),
                                residentLatitued=_context.Addresses.Where(r=>r.UserId==a.ResidentId).Select(x=>x.Latitude).FirstOrDefault(),
                                residentLongitued=_context.Addresses.Where(r=>r.UserId==a.ResidentId).Select(x=>x.Longitude).FirstOrDefault()
                                 
                             

                            })
                            .ToList()
                        
                    })
                    .FirstOrDefaultAsync();

                if (user == null)
                    return NotFound("User nahi mila");

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
           }
}
