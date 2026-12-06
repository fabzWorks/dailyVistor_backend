using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    [Table("PaymentCycle")]
    public class PaymentCycleEntity
    {
        [Key, Column("payment_cycle_id")]
        public int PaymentCycleId { get; set; }

        [Column("subscription_id")]
        public int SubscriptionId { get; set; }

        [Column("period_start")]
        public DateTime PeriodStart { get; set; }

        [Column("period_end")]
        public DateTime PeriodEnd { get; set; }

        [Column("present_days")]
        public int PresentDays { get; set; }

        [Column("total_amount")]
        public decimal TotalAmount { get; set; }

        [Column("status")]
        public string Status { get; set; } = "DUE";

        [Column("is_final")]
        public bool IsFinal { get; set; }

        [Column("paid_at")]
        public DateTime? PaidAt { get; set; }
    }
}
