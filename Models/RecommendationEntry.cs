using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Recommendation")]
public sealed class RecommendationEntry
{
    [Key]
    [Column("recommendation_id")]
    public int RecommendationId { get; set; }

    [Column("sender_user_id")]
    public int SenderUserId { get; set; }

    [Column("recipient_user_id")]
    public int RecipientUserId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("service_id")]
    public int ServiceId { get; set; }

    [Column("message")]
    public string? Message { get; set; }

    [Column("service_start_on", TypeName = "date")]
    public DateTime? ServiceStartOn { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
