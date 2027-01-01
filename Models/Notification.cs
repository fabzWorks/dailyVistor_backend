using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Notification")]
public sealed class Notification
{
    [Column("notification_id")]
    public int NotificationId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("message")]
    public string Message { get; set; } = string.Empty;

    [Column("type")]
    public string Type { get; set; } = string.Empty;

    [Column("recommendation_id")]
    public int? RecommendationId { get; set; }

    [Column("provider_id")]
    public int? ProviderId { get; set; }

    [Column("split_service_id")]
    public int? SplitServiceId { get; set; }

    [Column("is_read")]
    public bool IsRead { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
