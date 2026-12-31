using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("SpecificRating")]
public sealed class SpecificRatingEntry
{
    [Key]
    [Column("specific_rating_id")]
    public int SpecificRatingId { get; set; }

    [Column("subscription_id")]
    public int SubscriptionId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("resident_user_id")]
    public int ResidentUserId { get; set; }

    [Column("service_date", TypeName = "date")]
    public DateTime ServiceDate { get; set; }

    [Column("service_type")]
    public string ServiceType { get; set; } = string.Empty;

    [Column("rating", TypeName = "decimal(2,1)")]
    public decimal Rating { get; set; }

    [Column("time_rating")]
    public int TimeRating { get; set; }

    [Column("quality_rating")]
    public int? QualityRating { get; set; }

    [Column("quantity_rating")]
    public int? QuantityRating { get; set; }

    [Column("behaviour_rating")]
    public int BehaviourRating { get; set; }

    [Column("review")]
    public string? Review { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
