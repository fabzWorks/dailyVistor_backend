using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("SplitService")]
public sealed class SplitService
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    [Column("split_service_id")]
    public int SplitServiceId { get; set; }

    [Column("initiator_id")]
    public int InitiatorId { get; set; }

    [Column("provider_user_id")]
    public int ProviderUserId { get; set; }

    [Column("first_neighbour_id")]
    public int FirstNeighbourId { get; set; }

    [Column("second_neighbour_id")]
    public int SecondNeighbourId { get; set; }

    [Column("first_accepted")]
    public bool FirstAccepted { get; set; }

    [Column("second_accepted")]
    public bool SecondAccepted { get; set; }

    [Column("status")]
    public string Status { get; set; } = "NEIGHBOURS_PENDING";
}
