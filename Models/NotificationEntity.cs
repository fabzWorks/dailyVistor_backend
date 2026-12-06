using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Notification" ka naqsha. Har property = ek column.
    [Table("Notification")]
    public class NotificationEntity
    {
        [Key] [Column("notification_id")]
        public int NotificationId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("title")]
        public string Title { get; set; } = "";

        [Column("message")]
        public string Message { get; set; } = "";

        [Column("type")]
        public string Type { get; set; } = "VISIT";

        [Column("payment_cycle_id")]
        public int? PaymentCycleId { get; set; }

        [Column("is_read")]
        public bool IsRead { get; set; } = false;

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
