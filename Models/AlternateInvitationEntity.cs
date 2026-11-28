using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "AlternateInvitation" ka naqsha. Har property = ek column.
    [Table("AlternateInvitation")]
    public class AlternateInvitationEntity
    {
        [Key] [Column("invitation_id")]
        public int InvitationId { get; set; }

        [Column("requester_id")]
        public int RequesterId { get; set; }

        [Column("invitee_id")]
        public int InviteeId { get; set; }

        [Column("status")]
        public string Status { get; set; } = "PENDING";

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; }

        [Column("responded_at")]
        public DateTime? RespondedAt { get; set; }
    }
}
