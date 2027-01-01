using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class RatingAdvertisementController(AppDbContext context) : ControllerBase
{
    internal const string NotificationType = "TOP_RATED_VISITOR";

    [HttpPost("top-rated-visitor")]
    public async Task<IActionResult> PromoteTopRatedVisitor()
    {
        var providers = await (
            from provider in context.BookableProviders
            join user in context.Users on provider.UserId equals user.UserId
            join address in context.LatestAddresses on user.UserId equals address.UserId
            join service in context.Services on provider.ServiceId equals service.ServiceId
            where user.Role == "PROVIDER"
                && context.ProviderPrices.Any(price => price.ProviderId == provider.ProviderId
                    && context.Products.Any(product => product.ProductId == price.ProductId && product.ServiceId == provider.ServiceId))
            select new
            {
                provider.ProviderId, provider.ServiceRadiusKm, user.UserName, service.Service, address.Latitude, address.Longitude
            }).ToListAsync();

        var ratings = await ProviderRatingHelper.GetSummariesAsync(
            context, providers.Select(provider => provider.ProviderId).ToArray(), roundAverage: false);
        var ranked = providers.Where(provider => ratings.ContainsKey(provider.ProviderId))
            .OrderByDescending(provider => ratings[provider.ProviderId].AverageRating)
            .ThenByDescending(provider => ratings[provider.ProviderId].RatingCount)
            .ThenBy(provider => provider.ProviderId)
            .ToList();

        var residents = await (
            from address in context.LatestAddresses
            join user in context.Users on address.UserId equals user.UserId
            where user.Role == "RESIDENT"
            select new { user.UserId, address.Latitude, address.Longitude }).ToListAsync();

        var ads = new Dictionary<int, Notification>();
        foreach (var resident in residents)
        {
            var best = ranked.FirstOrDefault(provider => NotificationController.DistanceKm(
                provider.Latitude, provider.Longitude, resident.Latitude, resident.Longitude) <= provider.ServiceRadiusKm);
            if (best == null) continue;

            ads.Add(resident.UserId, new Notification
            {
                UserId = resident.UserId,
                ProviderId = best.ProviderId,
                Type = NotificationType,
                Title = $"Top-rated {best.Service} visitor in your area",
                Message = $"{best.UserName} offers {best.Service} in your area. View their ratings, services and prices before subscribing.",
            });
        }

        int notifiedCount = ads.Count;
        int providerCount = ads.Values.Select(ad => ad.ProviderId).Distinct().Count();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var visibleAds = await RatedAds().OrderByDescending(ad => ad.NotificationId)
            .Select(ad => new { ad.NotificationId, ad.UserId, ad.ProviderId }).ToListAsync();
        var obsoleteIds = new List<int>();
        foreach (var visible in visibleAds)
        {
            // Keep the current ad for this resident when the winning visitor is unchanged.
            if (ads.TryGetValue(visible.UserId, out var selected) && selected.ProviderId == visible.ProviderId)
                ads.Remove(visible.UserId);
            else
                obsoleteIds.Add(visible.NotificationId);
        }

        if (obsoleteIds.Count > 0)
            await RatedAds().Where(ad => obsoleteIds.Contains(ad.NotificationId)).ExecuteDeleteAsync();
        context.Notifications.AddRange(ads.Values);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            active = notifiedCount > 0,
            message = notifiedCount > 0
                ? "Top-rated visitor ads are running for residents in the service areas."
                : "No rated visitor with prices and a saved location can serve the residents with saved locations.",
            notifiedCount,
            providerCount,
        });
    }

    [HttpDelete("top-rated-visitor")]
    public async Task<IActionResult> StopTopRatedVisitorAdvertisement()
    {
        var removedCount = await RatedAds().ExecuteDeleteAsync();
        return Ok(new { message = "Rating ads have been stopped.", removedCount });
    }

    private IQueryable<Notification> RatedAds() => context.Notifications.Where(ad => ad.Type == NotificationType);
}
