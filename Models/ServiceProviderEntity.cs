using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "ServiceProvider" ka naqsha. Har property = ek column.
    [Table("ServiceProvider")]
    public class ServiceProviderEntity
    {
        [Key] [Column("provider_id")]
        public int ProviderId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("service_radius_km")]
        public int ServiceRadiusKm { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("rating")]
        public decimal Rating { get; set; } = 4.8m;
    }
}
