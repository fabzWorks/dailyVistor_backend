using System.Data;
using System.Security.Claims;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Authorize(Roles = "PROVIDER")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/advertisement-packages")]
public sealed class AdvertisementPackageController(AppDbContext context) : ControllerBase
{
    internal const string SessionScheme = "DailyVisitorAccount";

    private static readonly Package[] Packages =
    [
        new("Basic", 100m, 100, 2),
        new("Standard", 500m, 600, 2),
        new("Premium", 1000m, 1200, 3),
    ];

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var provider = await CurrentProvider();
        return provider == null ? NotFound(new { message = "Visitor profile not found." }) : Ok(await GetState(provider.ProviderId));
    }

    [HttpPost("purchase")]
    public async Task<IActionResult> Purchase(PurchaseInput input)
    {
        var package = Packages.SingleOrDefault(package => package.Name.Equals(input.PackageName, StringComparison.OrdinalIgnoreCase));
        if (package == null || input.PurchaseKey == Guid.Empty)
            return BadRequest(new { message = "Choose a valid advertisement package." });

        var provider = await CurrentProvider();
        if (provider == null) return NotFound(new { message = "Visitor profile not found." });
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        if (await context.LockBookableProvider(provider.ProviderId) == 0)
            return Conflict(new { message = "This visitor is no longer accepting subscriptions." });

        var purchases = context.AdvertisementPackagePurchases.Where(purchase => purchase.ProviderId == provider.ProviderId);
        string purchaseKey = input.PurchaseKey.ToString("D");
        var prior = await purchases.SingleOrDefaultAsync(purchase => purchase.PurchaseKey == purchaseKey);
        if (prior != null)
            return prior.PackageName == package.Name
                ? Ok(await GetState(provider.ProviderId))
                : Conflict(new { message = "That purchase was already used for another package." });

        if (await purchases.AnyAsync(purchase => purchase.ImpressionsUsed < purchase.ImpressionLimit))
            return Conflict(new { message = "Use the remaining impressions from your current package before buying another." });

        bool hasAddress = await context.Addresses.AnyAsync(address => address.UserId == provider.UserId);
        bool hasOffer = await context.ProviderPrices.AnyAsync(price => price.ProviderId == provider.ProviderId
            && context.Products.Any(product => product.ProductId == price.ProductId && product.ServiceId == provider.ServiceId));
        if (!hasAddress || !hasOffer)
            return Conflict(new { message = "Add your service location and product prices before buying an ad package." });

        context.AdvertisementPackagePurchases.Add(new AdvertisementPackagePurchase
        {
            ProviderId = provider.ProviderId,
            PurchaseKey = purchaseKey,
            PackageName = package.Name,
            Cost = package.Cost,
            ImpressionLimit = package.ImpressionLimit,
            CoverageRadiusKm = package.CoverageRadiusKm,
            Active = true,
            PurchasedAt = context.Clock.Now,
        });
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(await GetState(provider.ProviderId));
    }

    [HttpPut("{purchaseId:int}/active")]
    public async Task<IActionResult> SetActive(int purchaseId, ActiveInput input)
    {
        var provider = await CurrentProvider();
        if (provider == null) return NotFound(new { message = "Visitor profile not found." });

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        if (await context.LockBookableProvider(provider.ProviderId) == 0)
            return Conflict(new { message = "This visitor is no longer accepting subscriptions." });
        var purchase = context.AdvertisementPackagePurchases.Where(purchase =>
            purchase.PurchaseId == purchaseId && purchase.ProviderId == provider.ProviderId);
        var record = await purchase.SingleOrDefaultAsync();
        if (record == null) return NotFound(new { message = "Advertisement package not found." });
        if (input.Active && record.ImpressionsUsed >= record.ImpressionLimit)
            return Conflict(new { message = "This package has used all of its impressions." });

        await purchase.ExecuteUpdateAsync(update => update.SetProperty(row => row.Active, input.Active));
        await transaction.CommitAsync();
        return Ok(await GetState(provider.ProviderId));
    }

    private async Task<ServiceProviderProfile?> CurrentProvider()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return null;
        return await context.ServiceProviders.SingleOrDefaultAsync(provider => provider.UserId == userId);
    }

    private async Task<object> GetState(int providerId)
    {
        var purchases = context.AdvertisementPackagePurchases.Where(purchase => purchase.ProviderId == providerId);
        var latest = await purchases.OrderByDescending(purchase => purchase.PurchaseId)
            .Select(purchase => new
            {
                purchase.PurchaseId, purchase.PackageName, purchase.Cost, purchase.CoverageRadiusKm, purchase.ImpressionLimit,
                purchase.ImpressionsUsed, Remaining = purchase.ImpressionLimit - purchase.ImpressionsUsed,
                purchase.Active, purchase.PurchasedAt,
            }).FirstOrDefaultAsync();
        return new
        {
            Packages, CurrentPackage = latest,
            TotalCharges = await purchases.SumAsync(purchase => purchase.Cost),
            CanRun = await context.BookableProviders.AnyAsync(provider => provider.ProviderId == providerId),
        };
    }

    internal static async Task<HashSet<int>> FeatureMatches(AppDbContext context, int residentId, Guid searchId,
        IReadOnlyDictionary<int, double> distances)
    {
        if (distances.Count == 0) return [];
        int[] providerIds = distances.Keys.ToArray();
        string searchKey = searchId.ToString("D");
        var impressions = context.AdvertisementImpressions.Where(impression => impression.ResidentId == residentId
            && impression.SearchKey == searchKey && providerIds.Contains(impression.ProviderId));
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var campaigns = await context.AdvertisementPackagePurchases
            .Where(purchase => providerIds.Contains(purchase.ProviderId) && purchase.Active && purchase.ImpressionsUsed < purchase.ImpressionLimit)
            .OrderBy(purchase => purchase.ProviderId)
            .ToListAsync();

        foreach (var campaign in campaigns)
        {
            int providerId = campaign.ProviderId;
            if (distances[providerId] > campaign.CoverageRadiusKm || await context.LockBookableProvider(providerId) == 0)
                continue;
            if (await impressions.AnyAsync(impression => impression.ProviderId == providerId))
                continue;

            // The provider lock serializes allocation with purchases, pause and account departure.
            var purchase = context.AdvertisementPackagePurchases.Where(row => row.PurchaseId == campaign.PurchaseId
                && row.Active && row.ImpressionsUsed < row.ImpressionLimit);
            var current = await purchase.SingleOrDefaultAsync();
            if (current == null) continue;
            int newUsage = current.ImpressionsUsed + 1;
            await purchase.ExecuteUpdateAsync(update => update
                .SetProperty(row => row.ImpressionsUsed, newUsage)
                .SetProperty(row => row.Active, newUsage < current.ImpressionLimit));
            context.AdvertisementImpressions.Add(new AdvertisementImpression
            {
                PurchaseId = current.PurchaseId, ProviderId = providerId, ResidentId = residentId, SearchKey = searchKey,
            });
        }

        await context.SaveChangesAsync();
        var featured = (await impressions.Select(impression => impression.ProviderId).ToListAsync()).ToHashSet();
        await transaction.CommitAsync();
        return featured;
    }

    private sealed record Package(string Name, decimal Cost, int ImpressionLimit, int CoverageRadiusKm);
    public sealed record PurchaseInput(string PackageName, Guid PurchaseKey);
    public sealed record ActiveInput(bool Active);
}
