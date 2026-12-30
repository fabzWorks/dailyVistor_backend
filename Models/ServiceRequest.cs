using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("ServiceRequest")]
public sealed class ServiceRequest
{
    [Key]
    [Column("request_id")]
    public int RequestId { get; set; }

    [Column("resident_id")]
    public int ResidentId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("service_id")]
    public int ServiceId { get; set; }

    [Column("start_date", TypeName = "date")]
    public DateTime StartDate { get; set; }

    [Column("address_id")]
    public int? AddressId { get; set; }

    [Column("selected_days")]
    public string SelectedDays { get; set; } = "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";

    [Column("from_time", TypeName = "time")]
    public TimeSpan FromTime { get; set; }

    [Column("to_time", TypeName = "time")]
    public TimeSpan ToTime { get; set; }

    [Column("status")]
    public string? Status { get; set; } = "PENDING";

    [Column("request_type")]
    public string RequestType { get; set; } = "SUBSCRIPTION";

    [Column("billing_cycle")]
    public string BillingCycle { get; set; } = "MONTHLY";

    [Column("total_amount", TypeName = "decimal(10,2)")]
    public decimal? TotalAmount { get; set; }

    [Column("payment_status")]
    public string? PaymentStatus { get; set; } = "NONE";

    [Column("payment_method")]
    public string? PaymentMethod { get; set; }

    [Column("paid_at")]
    public DateTime? PaidAt { get; set; }

    [Column("delivered_at")]
    public DateTime? DeliveredAt { get; set; }

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
