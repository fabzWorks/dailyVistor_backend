using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "ServiceRequest" ka naqsha. Har property = ek column.
    [Table("ServiceRequest")]
    public class ServiceRequestEntity
    {
        [Key] [Column("request_id")]
        public int RequestId { get; set; }

        [Column("resident_id")]
        public int ResidentId { get; set; }

        [Column("provider_id")]
        public int ProviderId { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("start_date")]
        public DateTime StartDate { get; set; }

        [Column("address_id")]
        public int? AddressId { get; set; }

        [Column("selected_days")]
        public string SelectedDays { get; set; } = "";

        [Column("from_time")]
        public TimeSpan FromTime { get; set; }

        [Column("to_time")]
        public TimeSpan ToTime { get; set; }

        [Column("status")]
        public string Status { get; set; } = "PENDING";

        [Column("notes")]
        public string? Notes { get; set; }

        [Column("groups_json")]
        public string? GroupsJson { get; set; }

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime? CreatedAt { get; set; }
    }
}
