using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("AlternateInvitation")]
public sealed class AlternateInvitation
{
    [Key]
    [Column("invitation_id")]
    public int InvitationId { get; set; }

    [Column("requester_id")]
    public int RequesterId { get; set; }

    [Column("invitee_id")]
    public int InviteeId { get; set; }

    [Column("status")]
    public string Status { get; set; } = "PENDING";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("responded_at")]
    public DateTime? RespondedAt { get; set; }
}
