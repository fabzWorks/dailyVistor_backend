using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Alternate")]
public sealed class Alternate
{
    [Key]
    [Column("alternate_id")]
    public int AlternateId { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("user_role")]
    public string UserRole { get; set; } = string.Empty;

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("phone")]
    public string Phone { get; set; } = string.Empty;

    [Column("address")]
    public string? Address { get; set; }

    [Column("location_note")]
    public string? LocationNote { get; set; }

    [Column("alternate_type")]
    public string AlternateType { get; set; } = "NEIGHBOUR";

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }

    [Column("linked_user_id")]
    public int? LinkedUserId { get; set; }
}
