using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("ServiceProvider")]
public sealed class ServiceProviderProfile
{
    [Key]
    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("service_id")]
    public int ServiceId { get; set; }

    [Column("service_radius_km")]
    public int ServiceRadiusKm { get; set; } = 5;

    [Column("rating", TypeName = "decimal(2,1)")]
    public decimal Rating { get; set; } = 4.8m;

    [Column("simple_ad_active")]
    public bool SimpleAdActive { get; set; }
}
