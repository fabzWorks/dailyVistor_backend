namespace fyp2.Models;

public sealed class ProviderSummary
{
    public int ProviderId { get; init; }
    public int UserId { get; init; }
    public string UserName { get; init; } = "";
    public string UserEmail { get; init; } = "";
    public string ContactNo { get; init; } = "";
    public string UserImage { get; init; } = "";
    public int ServiceRadiusKm { get; init; }
    public int ServiceId { get; init; }
    public string ServiceName { get; init; } = "";
    public decimal Rating { get; set; }
    public int RatingCount { get; set; }
}
