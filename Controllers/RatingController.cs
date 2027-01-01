using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RatingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RatingController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/rating
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RatingEntry request)
        {
            if (request.Rating < 0 || request.Rating > 5)
            {
                return BadRequest(new { message = "Rating 0 se 5 ke darmiyan honi chahiye." });
            }

            var subscription = await _context.Subscriptions
                .FirstOrDefaultAsync(s => s.SubscriptionId == request.SubscriptionId);

            if (subscription == null)
            {
                return NotFound(new { message = "Subscription nahi mili." });
            }

            if (subscription.ResidentId != request.ResidentUserId ||
                subscription.ProviderId != request.ProviderId)
            {
                return BadRequest(new { message = "Resident aur provider IDs subscription se match nahi kartin." });
            }

            var rating = new RatingEntry
            {
                SubscriptionId = request.SubscriptionId,
                ProviderId = request.ProviderId,
                ResidentUserId = request.ResidentUserId,
                Rating = request.Rating,
                Review = request.Review,
                CreatedAt = DateTime.UtcNow
            };

            _context.Ratings.Add(rating);
            await _context.SaveChangesAsync();
            var providerSummary = await ProviderRatingHelper.RecalculateAsync(_context, request.ProviderId);
            return Created($"/api/rating/{rating.RatingId}", new
            {
                rating.RatingId,
                rating.ProviderId,
                rating.Rating,
                AverageRating = providerSummary.AverageRating,
                RatingCount = providerSummary.RatingCount
            });
        }
    }
}
