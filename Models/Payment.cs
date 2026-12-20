using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Payment")]
public sealed class Payment
{
    [Key]
    [Column("payment_id")]
    public int PaymentId { get; set; }

    [Column("subscription_id")]
    public int SubscriptionId { get; set; }

    [Column("billing_month")]
    public string BillingMonth { get; set; } = string.Empty;

    [Column("present_days")]
    public int PresentDays { get; set; } = 0;

    [Column("daily_rate", TypeName = "decimal(10,2)")]
    public decimal DailyRate { get; set; } = 200.00m;

    [Column("total_amount", TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; } = 0.00m;

    [Column("status")]
    public string Status { get; set; } = "PENDING";

    [Column("payment_method")]
    public string? PaymentMethod { get; set; } = "CASH";

    [Column("payment_date", TypeName = "date")]
    public DateTime? PaymentDate { get; set; }

    [Column("confirmed_by_provider")]
    public bool ConfirmedByProvider { get; set; } = false;

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
