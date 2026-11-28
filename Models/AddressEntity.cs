using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Address" ka naqsha. Har property = ek column.
    [Table("Address")]
    public class AddressEntity
    {
        [Key] [Column("address_id")]
        public int AddressId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("latitude")]
        public decimal Latitude { get; set; }

        [Column("longitude")]
        public decimal Longitude { get; set; }

        [Column("country")]
        public string? Country { get; set; }

        [Column("province")]
        public string? Province { get; set; }

        [Column("city")]
        public string? City { get; set; }

        [Column("area")]
        public string? Area { get; set; }

        [Column("address_line")]
        public string? AddressLine { get; set; }

        [Column("location_type")]
        public string? LocationType { get; set; }

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
