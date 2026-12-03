using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Alternate" ka naqsha. Har property = ek column.
    [Table("Alternate")]
    public class AlternateEntity
    {
        [Key] [Column("alternate_id")]
        public int AlternateId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("linked_user_id")]
        public int? LinkedUserId { get; set; }

        [Column("user_role")]
        public string UserRole { get; set; } = "";

        [Column("name")]
        public string Name { get; set; } = "";

        [Column("phone")]
        public string Phone { get; set; } = "";

        [Column("address")]
        public string? Address { get; set; }

        [Column("location_note")]
        public string? LocationNote { get; set; }

        [Column("alternate_type")]
        public string AlternateType { get; set; } = "NEIGHBOUR";

        [Column("status")]
        public string Status { get; set; } = "ACTIVE";

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
