using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Attendance" ka naqsha. Har property = ek column.
    [Table("Attendance")]
    public class AttendanceEntity
    {
        [Key] [Column("attendance_id")]
        public int AttendanceId { get; set; }

        [Column("subscription_id")]
        public int SubscriptionId { get; set; }

        [Column("attendance_date")]
        public DateTime AttendanceDate { get; set; }

        [Column("status")]
        public string Status { get; set; } = "PENDING";

        [Column("visit_status")]
        public string VisitStatus { get; set; } = "UPCOMING";

        [Column("is_skipped")]
        public bool IsSkipped { get; set; } = false;

        [Column("quantity")]
        public decimal? Quantity { get; set; }

        [Column("notes")]
        public string? Notes { get; set; }

        [Column("marked_by")]
        public string? MarkedBy { get; set; }

        [Column("updated_at")] [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public DateTime? UpdatedAt { get; set; }

        [Column("resident_note")]
        public string? ResidentNote { get; set; }

        [Column("near_notified_at")]
        public DateTime? NearNotifiedAt { get; set; }

        [Column("arrived_at")]
        public DateTime? ArrivedAt { get; set; }
    }
}
