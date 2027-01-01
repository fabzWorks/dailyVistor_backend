using fyp2.Data;
using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

internal static class ProviderRatingHelper
{
    internal sealed record Summary(decimal AverageRating, int RatingCount);

    internal static async Task<Dictionary<int, Summary>> GetSummariesAsync(
        AppDbContext context, IReadOnlyCollection<int>? providerIds = null, bool roundAverage = true)
    {
        var genericRatings = context.Ratings.Select(rating => new { rating.ProviderId, Score = rating.Rating });
        var specificRatings = context.SpecificRatings.Select(rating => new { rating.ProviderId, Score = rating.Rating });
        var ratings = genericRatings.Concat(specificRatings);
        if (providerIds != null) ratings = ratings.Where(rating => providerIds.Contains(rating.ProviderId));
        var scores = await ratings.ToListAsync();

        return scores.GroupBy(rating => rating.ProviderId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    decimal average = group.Average(item => item.Score);
                    return new Summary(roundAverage ? Math.Round(average, 1, MidpointRounding.AwayFromZero) : average, group.Count());
                });
    }

    internal static async Task<Summary> RecalculateAsync(AppDbContext context, int providerId)
    {
        var summary = (await GetSummariesAsync(context, new[] { providerId }))
            .GetValueOrDefault(providerId, new Summary(0m, 0));
        await context.ServiceProviders
            .Where(provider => provider.ProviderId == providerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(provider => provider.Rating, summary.AverageRating));
        return summary;
    }

    internal static async Task ApplyToAsync(AppDbContext context, IReadOnlyCollection<ProviderSummary> providers)
    {
        if (providers.Count == 0) return;
        var summaries = await GetSummariesAsync(context, providers.Select(provider => provider.ProviderId).ToArray());
        foreach (var provider in providers)
        {
            var summary = summaries.GetValueOrDefault(provider.ProviderId);
            provider.Rating = summary?.AverageRating ?? 0m;
            provider.RatingCount = summary?.RatingCount ?? 0;
        }
    }
}
