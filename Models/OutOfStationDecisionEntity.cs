using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "OutOfStationDecision" ka naqsha. Har property = ek column.
    [Table("OutOfStationDecision")]
    public class OutOfStationDecisionEntity
    {
        [Key] [Column("decision_id")]
        public int DecisionId { get; set; }

        [Column("oos_id")]
        public int OosId { get; set; }

        [Column("subscription_id")]
        public int SubscriptionId { get; set; }

        [Column("service_date")]
        public DateTime ServiceDate { get; set; }

        [Column("action")]
        public string Action { get; set; } = "";

        [Column("alternate_id")]
        public int? AlternateId { get; set; }

        [Column("coverage_status")]
        public string? CoverageStatus { get; set; }

        [Column("recipient_user_id")]
        public int? RecipientUserId { get; set; }

        [Column("responded_at")]
        public DateTime? RespondedAt { get; set; }

        [Column("notes")]
        public string? Notes { get; set; }

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; }
    }
}
