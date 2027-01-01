using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("OutOfStation")]
public sealed class OutOfStation
{
    [Key]
    [Column("oos_id")]
    public int OosId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("user_role")]
    public string UserRole { get; set; } = string.Empty;

    [Column("subscription_id")]
    public int? SubscriptionId { get; set; }

    [Column("start_date", TypeName = "date")]
    public DateTime StartDate { get; set; }

    [Column("end_date", TypeName = "date")]
    public DateTime EndDate { get; set; }

    [Column("action")]
    public string Action { get; set; } = "PAUSE";

    [Column("late_visit_from", TypeName = "time")]
    public TimeSpan? LateVisitFrom { get; set; }

    [Column("late_visit_to", TypeName = "time")]
    public TimeSpan? LateVisitTo { get; set; }

    [Column("alternate_id")]
    public int? AlternateId { get; set; }

    [Column("alternate_user_id")]
    public int? AlternateUserId { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
