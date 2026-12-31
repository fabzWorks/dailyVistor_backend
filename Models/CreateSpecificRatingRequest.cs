using System.ComponentModel.DataAnnotations;

namespace fyp2.Models;

public sealed class CreateSpecificRatingRequest
{
    [Range(1, int.MaxValue)]
    public int SubscriptionId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProviderId { get; set; }

    [Range(1, int.MaxValue)]
    public int ResidentUserId { get; set; }

    public DateTime ServiceDate { get; set; }

    [Range(1, 5)]
    public int TimeRating { get; set; }

    [Range(1, 5)]
    public int? QualityRating { get; set; }

    [Range(1, 5)]
    public int? QuantityRating { get; set; }

    [Range(1, 5)]
    public int BehaviourRating { get; set; }

    [MaxLength(255)]
    public string? Review { get; set; }
}
