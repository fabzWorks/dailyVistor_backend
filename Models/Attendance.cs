using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Attendance")]
public sealed class Attendance
{
    [Key]
    [Column("attendance_id")]
    public int AttendanceId { get; set; }

    [Column("subscription_id")]
    public int SubscriptionId { get; set; }

    [Column("attendance_date", TypeName = "date")]
    public DateTime AttendanceDate { get; set; }

    [Column("status")]
    public string Status { get; set; } = "PENDING";

    [Column("visit_status")]
    public string? VisitStatus { get; set; } = "SCHEDULED";

    [Column("marked_by")]
    public string MarkedBy { get; set; } = "SYSTEM";

    [Column("marked_at")]
    public DateTime? MarkedAt { get; set; }

    [Column("is_skipped")]
    public bool? IsSkipped { get; set; } = false;

    [Column("quantity", TypeName = "decimal(10,2)")]
    public decimal? Quantity { get; set; } = 1.00m;

    [Column("requested_quantity", TypeName = "decimal(10,2)")]
    public decimal? RequestedQuantity { get; set; }

    [Column("requested_is_skipped")]
    public bool? RequestedIsSkipped { get; set; }

    [Column("requested_notes")]
    public string? RequestedNotes { get; set; }

    [Column("requested_at")]
    public DateTime? RequestedAt { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("instructions")]
    public string? Instructions { get; set; }

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }
}
