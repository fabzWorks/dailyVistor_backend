using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/recommendations")]
public sealed class RecommendationController : ControllerBase
{
    private readonly AppDbContext _context;

    public RecommendationController(AppDbContext context) => _context = context;

    [HttpGet("providers/{residentUserId:int}")]
    public async Task<IActionResult> GetRecommendedVisitors(int residentUserId)
    {
        bool residentExists = await _context.Users.AnyAsync(user => user.UserId == residentUserId && user.Role == "RESIDENT");
        if (!residentExists) return NotFound(new { message = "Resident account nahi mila." });

        var visitors = await (from provider in _context.ServiceProviders
                              join user in _context.Users on provider.UserId equals user.UserId
                              join service in _context.Services on provider.ServiceId equals service.ServiceId
                              where user.Role == "PROVIDER" && _context.ProviderPrices.Any(price => price.ProviderId == provider.ProviderId)
                              select new { provider.ProviderId, provider.ServiceId, ProviderName = user.UserName, user.UserImage, ServiceName = service.Service, ProviderRating = provider.Rating })
            .ToListAsync();

        var specificAverages = await _context.SpecificRatings
            .GroupBy(rating => rating.ProviderId)
            .Select(group => new { ProviderId = group.Key, Average = group.Average(rating => rating.Rating) })
            .ToDictionaryAsync(row => row.ProviderId, row => row.Average);

        var results = visitors
            .Select(visitor => new
            {
                visitor.ProviderId,
                visitor.ProviderName,
                visitor.UserImage,
                visitor.ServiceId,
                visitor.ServiceName,
                Rating = (decimal)specificAverages.GetValueOrDefault(visitor.ProviderId, visitor.ProviderRating),
            })
            .Where(visitor => visitor.Rating >= 4m)
            .OrderByDescending(visitor => visitor.Rating)
            .ThenBy(visitor => visitor.ProviderName)
            .ToList();

        return Ok(results);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRecommendationRequest input)
    {
        var resident = await _context.Users.FirstOrDefaultAsync(user => user.UserId == input.SenderUserId && user.Role == "RESIDENT");
        if (resident == null) return NotFound(new { message = "Resident account nahi mila." });

        var neighbour = await _context.Alternates.FirstOrDefaultAsync(alternate =>
            alternate.AlternateId == input.RecipientAlternateId && alternate.UserId == input.SenderUserId
            && alternate.UserRole == "RESIDENT" && alternate.Status == "ACTIVE"
            && (alternate.AlternateType == "NEIGHBOUR" || alternate.AlternateType == "FAMILY") && alternate.LinkedUserId != null);
        if (neighbour?.LinkedUserId is not int recipientId)
            return BadRequest(new { message = "Recommendation ke liye linked resident neighbour select karein." });

        var visitor = await (from provider in _context.ServiceProviders
                             join user in _context.Users on provider.UserId equals user.UserId
                             join service in _context.Services on provider.ServiceId equals service.ServiceId
                             where provider.ProviderId == input.ProviderId && user.Role == "PROVIDER"
                             select new { provider.ProviderId, provider.ServiceId, provider.Rating, ProviderName = user.UserName, ServiceName = service.Service })
            .FirstOrDefaultAsync();
        if (visitor == null) return NotFound(new { message = "Visitor nahi mila." });

        var specificAverage = await _context.SpecificRatings.Where(rating => rating.ProviderId == visitor.ProviderId)
            .Select(rating => (decimal?)rating.Rating).AverageAsync();
        decimal rating = specificAverage ?? visitor.Rating;
        if (rating < 4m) return BadRequest(new { message = "Sirf 4 ya us se zyada rating wale visitor recommend ho sakte hain." });

        var recommendation = new RecommendationEntry
        {
            SenderUserId = input.SenderUserId,
            RecipientUserId = recipientId,
            ProviderId = visitor.ProviderId,
            ServiceId = visitor.ServiceId,
            Message = input.Message?.Trim(),
            CreatedAt = _context.Clock.LocalTime.DateTime,
        };
        _context.Recommendations.Add(recommendation);
        _context.Notifications.Add(new Notification
        {
            UserId = recipientId,
            Title = "Visitor Recommendation",
            Message = $"{resident.UserName} recommends {visitor.ProviderName} for {visitor.ServiceName} ({rating:0.0}/5).{(string.IsNullOrWhiteSpace(input.Message) ? string.Empty : $" Note: {input.Message.Trim()}")}",
            Type = "REQUEST",
            IsRead = false,
            CreatedAt = _context.Clock.LocalTime.DateTime,
        });
        await _context.SaveChangesAsync();

        return Created($"/api/recommendations/{recommendation.RecommendationId}", new
        {
            recommendation.RecommendationId,
            recommendation.RecipientUserId,
            recommendation.ProviderId,
            visitor.ProviderName,
            visitor.ServiceName,
            Rating = rating,
            recommendation.Message,
            recommendation.CreatedAt,
        });
    }
}
