using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Subscription")]
public sealed class Subscription
{
    [Key]
    [Column("subscription_id")]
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

    [Column("start_date", TypeName = "date")]
    public DateTime StartDate { get; set; }

    [Column("schedule")]
    public string Schedule { get; set; } = "Daily";

    [Column("visit_time")]
    public string VisitTime { get; set; } = "07:00 AM";

    [Column("visit_end_time")]
    public string VisitEndTime { get; set; } = "08:00 AM";

    [Column("daily_rate", TypeName = "decimal(10,2)")]
    public decimal DailyRate { get; set; } = 200.00m;

    [Column("product_details")]
    public string? ProductDetails { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("cancellation_effective_at", TypeName = "datetime")]
    public DateTime? CancellationEffectiveAt { get; set; }

    [Column("cancellation_replacement_provider_id")]
    public int? CancellationReplacementProviderId { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }

    [Column("pending_product_details")]
    public string? PendingProductDetails { get; set; }

    [Column("pending_daily_rate", TypeName = "decimal(10,2)")]
    public decimal? PendingDailyRate { get; set; }

    [Column("plan_change_status")]
    public string? PlanChangeStatus { get; set; } = "NONE";

    [Column("plan_change_notes")]
    public string? PlanChangeNotes { get; set; }

    [Column("plan_change_requested_at")]
    public DateTime? PlanChangeRequestedAt { get; set; }

    [Column("last_payment_date", TypeName = "date")]
    public DateTime? LastPaymentDate { get; set; }

    [Column("payment_request_status")]
    public string? PaymentRequestStatus { get; set; } = "NONE";

    [Column("payment_requested_amount", TypeName = "decimal(10,2)")]
    public decimal? PaymentRequestedAmount { get; set; } = 0.00m;

    [Column("payment_requested_at")]
    public DateTime? PaymentRequestedAt { get; set; }
}
