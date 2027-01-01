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

    [HttpGet("{recommendationId:int}")]
    public async Task<IActionResult> GetRecommendationDetails(int recommendationId, [FromQuery] int recipientUserId)
    {
        var recommendation = await _context.Recommendations
            .Where(row => row.RecommendationId == recommendationId && row.RecipientUserId == recipientUserId)
            .Select(row => new
            {
                row.RecommendationId,
                row.SenderUserId,
                row.RecipientUserId,
                row.ProviderId,
                row.ServiceId,
                row.Message,
                row.ServiceStartOn,
                row.CreatedAt,
            })
            .FirstOrDefaultAsync();
        if (recommendation == null) return NotFound(new { message = "Recommendation nahi mili." });

        var visitor = await (from provider in _context.BookableProviders
                             join user in _context.Users on provider.UserId equals user.UserId
                             join service in _context.Services on provider.ServiceId equals service.ServiceId
                             where provider.ProviderId == recommendation.ProviderId
                             select new
                             {
                                 provider.ProviderId,
                                 provider.UserId,
                                 provider.ServiceId,
                                 provider.ServiceRadiusKm,
                                 ProviderName = user.UserName,
                                 user.UserEmail,
                                 user.ContactNo,
                                 user.UserImage,
                                 ServiceName = service.Service,
                             })
            .FirstOrDefaultAsync();
        if (visitor == null) return NotFound(new { message = "Recommended visitor nahi mila." });

        var rating = await ProviderRatingHelper.RecalculateAsync(_context, visitor.ProviderId);
        var address = await _context.Addresses
            .Where(row => row.UserId == visitor.UserId)
            .OrderByDescending(row => row.AddressId)
            .Select(row => new { row.Area, row.AddressLine, row.City, row.Province })
            .FirstOrDefaultAsync();
        var prices = await _context.ProviderPrices
            .Where(price => price.ProviderId == visitor.ProviderId)
            .Join(_context.Products, price => price.ProductId, product => product.ProductId,
                (price, product) => new { product.ProductName, product.Unit, price.Price })
            .OrderBy(row => row.ProductName)
            .ToListAsync();
        var serviceSchedule = await _context.Shifts
            .Where(shift => shift.ProviderId == visitor.ProviderId)
            .OrderBy(shift => shift.StartTime)
            .Select(shift => new { shift.Days, shift.StartTime, shift.EndTime, shift.Label })
            .ToListAsync();
        var sender = await _context.Users
            .Where(user => user.UserId == recommendation.SenderUserId)
            .Select(user => new { user.UserName, user.Role })
            .FirstOrDefaultAsync();

        return Ok(new
        {
            recommendation.RecommendationId,
            recommendation.SenderUserId,
            SenderName = sender?.UserName ?? "Your neighbour",
            IsReplacement = sender?.Role == "PROVIDER",
            recommendation.ServiceStartOn,
            recommendation.RecipientUserId,
            recommendation.Message,
            recommendation.CreatedAt,
            visitor.ProviderId,
            visitor.ProviderName,
            visitor.UserEmail,
            visitor.ContactNo,
            visitor.UserImage,
            visitor.ServiceId,
            visitor.ServiceName,
            visitor.ServiceRadiusKm,
            Rating = rating.AverageRating,
            RatingCount = rating.RatingCount,
            Area = address?.Area,
            AddressLine = address?.AddressLine,
            City = address?.City,
            Province = address?.Province,
            PriceList = prices,
            ServiceSchedule = serviceSchedule,
        });
    }

    [HttpGet("providers/{residentUserId:int}")]
    public async Task<IActionResult> GetRecommendedVisitors(int residentUserId)
    {
        bool residentExists = await _context.Users.AnyAsync(user => user.UserId == residentUserId && user.Role == "RESIDENT");
        if (!residentExists) return NotFound(new { message = "Resident account nahi mila." });

        var visitors = await (from provider in _context.BookableProviders
                              join user in _context.Users on provider.UserId equals user.UserId
                              join service in _context.Services on provider.ServiceId equals service.ServiceId
                              where user.Role == "PROVIDER" && _context.ProviderPrices.Any(price => price.ProviderId == provider.ProviderId)
                              select new { provider.ProviderId, provider.ServiceId, ProviderName = user.UserName, user.UserImage, ServiceName = service.Service })
            .ToListAsync();

        var ratingSummaries = await ProviderRatingHelper.GetSummariesAsync(
            _context, visitors.Select(visitor => visitor.ProviderId).ToArray());

        var results = visitors
            .Select(visitor => new
            {
                visitor.ProviderId,
                visitor.ProviderName,
                visitor.UserImage,
                visitor.ServiceId,
                visitor.ServiceName,
                Rating = ratingSummaries.GetValueOrDefault(visitor.ProviderId)?.AverageRating ?? 0m,
                RatingCount = ratingSummaries.GetValueOrDefault(visitor.ProviderId)?.RatingCount ?? 0,
            })
            .Where(visitor => visitor.RatingCount > 0 && visitor.Rating >= 4m)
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

        var visitor = await (from provider in _context.BookableProviders
                             join user in _context.Users on provider.UserId equals user.UserId
                             join service in _context.Services on provider.ServiceId equals service.ServiceId
                             where provider.ProviderId == input.ProviderId && user.Role == "PROVIDER"
                             select new { provider.ProviderId, provider.ServiceId, ProviderName = user.UserName, ServiceName = service.Service })
            .FirstOrDefaultAsync();
        if (visitor == null) return NotFound(new { message = "Visitor nahi mila." });

        var summary = await ProviderRatingHelper.RecalculateAsync(_context, visitor.ProviderId);
        decimal rating = summary.AverageRating;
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
        await _context.SaveChangesAsync();

        _context.Notifications.Add(new Notification
        {
            UserId = recipientId,
            Title = "Visitor Recommendation",
            Message = $"{resident.UserName} recommends {visitor.ProviderName} for {visitor.ServiceName} ({rating:0.0}/5).{(string.IsNullOrWhiteSpace(input.Message) ? string.Empty : $" Note: {input.Message.Trim()}")}",
            Type = "RECOMMENDATION",
            RecommendationId = recommendation.RecommendationId,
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
