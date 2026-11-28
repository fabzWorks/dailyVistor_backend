using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Service" ka naqsha. Har property = ek column.
    [Table("Service")]
    public class ServiceEntity
    {
        [Key] [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("service")]
        public string ServiceName { get; set; } = "";
    }
}
