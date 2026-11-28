using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "OutOfStation" ka naqsha. Har property = ek column.
    [Table("OutOfStation")]
    public class OutOfStationEntity
    {
        [Key] [Column("oos_id")]
        public int OosId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("user_role")]
        public string UserRole { get; set; } = "";

        [Column("start_date")]
        public DateTime StartDate { get; set; }

        [Column("end_date")]
        public DateTime EndDate { get; set; }

        [Column("action")]
        public string Action { get; set; } = "PAUSE";

        [Column("alternate_id")]
        public int? AlternateId { get; set; }

        [Column("status")]
        public string Status { get; set; } = "ACTIVE";

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
