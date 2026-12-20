using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubscriptionresController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public SubscriptionresController(AppDbContext context)
        {
            _context = context;
        }

        // Resident ki subscriptions, schedule, visit times, rate, products, status aur resident/provider names deta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/subscriptionres/Getsubres/{id}
        [HttpGet("Getsubres/{id}")]
        public async Task<IActionResult> Getsubres(
            int id, CancellationToken cancellationToken)
        {
            var schedules = await _context.Subscriptions
                .Where(s => s.ResidentId == id)
                .Select(s => new
                {
                    s.SubscriptionId,
                    s.ResidentId,
                    ResidentName = _context.Users
                   .Where(u => u.UserId == s.ResidentId)
                   .Select(u => u.UserName)
                   .FirstOrDefault(),
                    s.AddressId,
                    s.CreatedAt,
                    s.DailyRate,
                    s.Schedule,
                    s.VisitTime,
                    s.VisitEndTime,
                    s.ProductDetails,
                    s.Status,
                    s.ProviderId,

                    // Get Provider Name
                    ProviderName = _context.ServiceProviders
                        .Where(p => p.ProviderId == s.ProviderId)
                        .Join(
                            _context.Users,
                            p => p.UserId,
                            u => u.UserId,
                            (p, u) => u.UserName
                        )
                        .FirstOrDefault()

                })
                .ToListAsync(cancellationToken);

            if (schedules.Count == 0)
            {
                return NotFound(new
                {
                    message = "No subscription found"
                });
            }

            return Ok(schedules);
        }
    }
}