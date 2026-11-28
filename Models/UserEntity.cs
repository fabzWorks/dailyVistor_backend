using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "User" ka naqsha. Har property = ek column.
    [Table("User")]
    public class UserEntity
    {
        [Key] [Column("user_id")]
        public int UserId { get; set; }

        [Column("user_name")]
        public string UserName { get; set; } = "";

        [Column("user_email")]
        public string UserEmail { get; set; } = "";

        [Column("user_password")]
        public string UserPassword { get; set; } = "";

        [Column("gender")]
        public string? Gender { get; set; }

        [Column("contact_no")]
        public string? ContactNo { get; set; }

        [Column("role")]
        public string Role { get; set; } = "";

        [Column("alert_radius_meters")]
        public int AlertRadiusMeters { get; set; } = 200;

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}