using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("ExtraServiceRequest")]
public sealed class ExtraServiceRequest
{
    [Key]
    [Column("extra_service_request_id")]
    public int ExtraServiceRequestId { get; set; }

    [Column("subscription_id")]
    public int SubscriptionId { get; set; }

    [Column("service_date", TypeName = "date")]
    public DateTime ServiceDate { get; set; }

    [Column("items_json", TypeName = "json")]
    public string ItemsJson { get; set; } = "[]";

    [Column("neighbour_id")]
    public int? NeighbourId { get; set; }

    [Column("recipient_name")]
    public string? RecipientName { get; set; }

    [Column("recipient_address")]
    public string? RecipientAddress { get; set; }

    [Column("total_amount", TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    [Column("status")]
    public string Status { get; set; } = "PENDING";

    [Column("is_paid")]
    public bool IsPaid { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("responded_at")]
    public DateTime? RespondedAt { get; set; }
}
