using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SpecificRatingController : ControllerBase
{
    private readonly AppDbContext _context;

    public SpecificRatingController(AppDbContext context) => _context = context;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSpecificRatingRequest request)
    {
        var subscription = await _context.Subscriptions
            .FirstOrDefaultAsync(item => item.SubscriptionId == request.SubscriptionId);
        if (subscription == null)
        {
            return NotFound(new { message = "Subscription nahi mili." });
        }

        if (subscription.ResidentId != request.ResidentUserId || subscription.ProviderId != request.ProviderId)
        {
            return BadRequest(new { message = "Resident aur provider IDs subscription se match nahi kartin." });
        }

        var service = await _context.Services
            .Where(item => item.ServiceId == subscription.ServiceId)
            .Select(item => item.Service)
            .FirstOrDefaultAsync();
        if (service == null)
        {
            return NotFound(new { message = "Service nahi mili." });
        }

        var kind = service.Contains("garbage", StringComparison.OrdinalIgnoreCase) ? "garbage"
            : service.Contains("newspaper", StringComparison.OrdinalIgnoreCase) ? "newspaper"
            : service.Contains("milk", StringComparison.OrdinalIgnoreCase) ? "milk"
            : string.Empty;
        if (string.IsNullOrEmpty(kind))
        {
            return BadRequest(new { message = "Is service ke liye specific rating setup nahi hai." });
        }

        bool invalidCriteria = kind switch
        {
            "milk" => request.QualityRating == null || request.QuantityRating == null,
            "newspaper" => request.QualityRating == null || request.QuantityRating != null,
            _ => request.QualityRating != null || request.QuantityRating != null,
        };
        if (invalidCriteria)
        {
            return BadRequest(new { message = "Rating criteria service ke mutabiq nahi hain." });
        }

        if (request.ServiceDate == default)
        {
            return BadRequest(new { message = "Delivery date required hai." });
        }
        var serviceDate = request.ServiceDate.Date;
        bool received = await _context.AttendanceRecords.AnyAsync(item =>
            item.SubscriptionId == request.SubscriptionId && item.AttendanceDate == serviceDate &&
            (item.VisitStatus == "APPROVED" || item.VisitStatus == "COMPLETED" || item.VisitStatus == "APPROVED_LATE"));
        if (!received)
        {
            return Conflict(new { message = "Rating se pehle resident delivery receive confirm kare." });
        }

        bool alreadyRated = await _context.SpecificRatings.AnyAsync(item =>
            item.SubscriptionId == request.SubscriptionId && item.ServiceDate == serviceDate);
        if (alreadyRated)
        {
            return Conflict(new { message = "Is delivery ki rating pehle submit ho chuki hai." });
        }

        var scores = new List<int> { request.TimeRating, request.BehaviourRating };
        if (request.QualityRating is int quality) scores.Add(quality);
        if (request.QuantityRating is int quantity) scores.Add(quantity);

        var rating = new SpecificRatingEntry
        {
            SubscriptionId = request.SubscriptionId,
            ProviderId = request.ProviderId,
            ResidentUserId = request.ResidentUserId,
            ServiceDate = serviceDate,
            ServiceType = service,
            Rating = Math.Round(scores.Sum() / (decimal)scores.Count, 1),
            TimeRating = request.TimeRating,
            QualityRating = request.QualityRating,
            QuantityRating = request.QuantityRating,
            BehaviourRating = request.BehaviourRating,
            Review = request.Review?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        _context.SpecificRatings.Add(rating);
        await _context.SaveChangesAsync();
        var providerSummary = await ProviderRatingHelper.RecalculateAsync(_context, request.ProviderId);
        return Created($"/api/specificrating/{rating.SpecificRatingId}", new
        {
            rating.SpecificRatingId,
            rating.ProviderId,
            rating.Rating,
            AverageRating = providerSummary.AverageRating,
            RatingCount = providerSummary.RatingCount
        });
    }
}
