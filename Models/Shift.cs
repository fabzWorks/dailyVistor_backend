using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Shift")]
public sealed class Shift
{
    [Key]
    [Column("shift_id")]
    public int ShiftId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("start_time")]
    public TimeSpan StartTime { get; set; }

    [Column("end_time")]
    public TimeSpan EndTime { get; set; }

    [Column("days")]
    public string Days { get; set; } = string.Empty;

    [Column("label")]
    public string? Label { get; set; }
    [Column("day")]
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [JsonIgnore]
    public string? Day { get; set; }
}
