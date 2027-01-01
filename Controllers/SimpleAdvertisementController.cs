using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/simple-ad/{providerUserId:int}")]
public sealed class SimpleAdvertisementController(AppDbContext context) : ControllerBase
{
    internal const string NotificationType = "SIMPLE_AD";

    [HttpGet]
    public async Task<IActionResult> Get(int providerUserId)
    {
        var state = await context.ServiceProviders
            .Where(p => p.UserId == providerUserId)
            .Select(p => new
            {
                Active = p.SimpleAdActive,
                CanRun = context.BookableProviders.Any(bookable => bookable.ProviderId == p.ProviderId),
            })
            .FirstOrDefaultAsync();
        return state == null ? NotFound(new { message = "Visitor profile not found." }) : Ok(state);
    }

    [HttpPut]
    public async Task<IActionResult> Set(int providerUserId, [FromBody] SimpleAdInput input)
    {
        var provider = await context.ServiceProviders.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == providerUserId);
        if (provider == null) return NotFound(new { message = "Visitor profile not found." });

        // Serialize ad changes with bookings and permanent departure.
        await using var transaction = await context.Database.BeginTransactionAsync();
        if (await context.LockBookableProvider(provider.ProviderId) == 0)
            return Conflict(new { message = "This visitor is no longer taking subscriptions." });

        var profile = context.ServiceProviders.Where(p => p.ProviderId == provider.ProviderId);
        bool active = await profile.Select(p => p.SimpleAdActive).SingleAsync();
        if (active == input.Active)
            return Ok(new { active, canRun = true, message = active ? "Your ad is already running." : "Your ad is already stopped." });

        if (!input.Active)
        {
            await StopAsync(context, provider.ProviderId);
            await transaction.CommitAsync();
            return Ok(new { active = false, canRun = true, message = "Your ad was stopped." });
        }

        var location = await context.Addresses.Where(a => a.UserId == providerUserId)
            .OrderByDescending(a => a.AddressId).FirstOrDefaultAsync();
        if (location == null) return Conflict(new { message = "Add your service location before running an ad." });

        bool hasPrices = await context.ProviderPrices.AnyAsync(price => price.ProviderId == provider.ProviderId
            && context.Products.Any(product => product.ProductId == price.ProductId && product.ServiceId == provider.ServiceId));
        if (!hasPrices) return Conflict(new { message = "Add your product or service prices before running an ad." });

        var addresses = await (from address in context.LatestAddresses
                               join resident in context.Users on address.UserId equals resident.UserId
                               where resident.Role == "RESIDENT"
                               select new { address.UserId, address.Latitude, address.Longitude }).ToListAsync();
        var residentIds = addresses.Where(a => NotificationController.DistanceKm(
                location.Latitude, location.Longitude, a.Latitude, a.Longitude) <= provider.ServiceRadiusKm)
            .Select(a => a.UserId).ToList();
        if (residentIds.Count == 0) return Ok(new { active = false, canRun = true, message = "No residents with a saved location are inside your service radius." });

        string name = await context.Users.Where(u => u.UserId == providerUserId).Select(u => u.UserName).SingleAsync();
        string service = await context.Services.Where(s => s.ServiceId == provider.ServiceId).Select(s => s.Service).SingleAsync();
        await profile.ExecuteUpdateAsync(update => update.SetProperty(p => p.SimpleAdActive, true));
        context.Notifications.AddRange(residentIds.Select(id => new Notification
        {
            UserId = id,
            ProviderId = provider.ProviderId,
            Type = NotificationType,
            Title = $"{service} in your area",
            Message = $"{name} is offering {service} near you.",
        }));
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { active = true, canRun = true, message = $"Your ad was sent to {residentIds.Count} resident(s) in your service radius." });
    }

    internal static async Task StopAsync(AppDbContext context, int providerId)
    {
        await context.ServiceProviders.Where(p => p.ProviderId == providerId && p.SimpleAdActive)
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.SimpleAdActive, false));
        await context.Notifications.Where(n => n.Type == NotificationType && n.ProviderId == providerId).ExecuteDeleteAsync();
    }

    public sealed record SimpleAdInput(bool Active);
}
