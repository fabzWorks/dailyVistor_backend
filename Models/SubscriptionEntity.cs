using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Subscription" ka naqsha. Har property = ek column.
    [Table("Subscription")]
    public class SubscriptionEntity
    {
        [Key] [Column("subscription_id")]
        public int SubscriptionId { get; set; }

        [Column("request_id")]
        public int? RequestId { get; set; }

        [Column("resident_id")]
        public int ResidentId { get; set; }

        [Column("provider_id")]
        public int ProviderId { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("address_id")]
        public int? AddressId { get; set; }

        [Column("start_date")]
        public DateTime? StartDate { get; set; }

        [Column("product_details")]
        public string ProductDetails { get; set; } = "Daily Service";

        [Column("schedule")]
        public string Schedule { get; set; } = "Daily";

        [Column("visit_time")]
        public string VisitTime { get; set; } = "07:00 AM";

        [Column("visit_end_time")]
        public string VisitEndTime { get; set; } = "08:00 AM";

        [Column("daily_rate")]
        public decimal DailyRate { get; set; } = 200.00m;

        [Column("groups_json")]
        public string? GroupsJson { get; set; }

        [Column("status")]
        public string Status { get; set; } = "ACTIVE";

        [Column("cancellation_requested_at")]
        public DateTime? CancellationRequestedAt { get; set; }

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
