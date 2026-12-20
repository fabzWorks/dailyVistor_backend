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

    [Column("notes")]
    public string? Notes { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
}
