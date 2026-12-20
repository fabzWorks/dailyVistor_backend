using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Service")]
public sealed class ServiceItem
{
    [Key]
    [Column("service_id")]
    public int ServiceId { get; set; }

    [Column("service")]
    public string Service { get; set; } = string.Empty;
}
