using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Rating")]
public sealed class RatingEntry
{
    [Key]
    [Column("rating_id")]
    public int RatingId { get; set; }

    [Column("subscription_id")]
    public int SubscriptionId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("resident_user_id")]
    public int ResidentUserId { get; set; }

    [Column("rating", TypeName = "decimal(2,1)")]
    public decimal Rating { get; set; }

    [Column("review")]
    public string? Review { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
