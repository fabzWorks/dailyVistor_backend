using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Shift" ka naqsha. Har property = ek column.
    [Table("Shift")]
    public class ShiftEntity
    {
        [Key] [Column("shift_id")]
        public int ShiftId { get; set; }

        [Column("provider_id")]
        public int ProviderId { get; set; }

        [Column("start_time")]
        public TimeSpan StartTime { get; set; }

        [Column("end_time")]
        public TimeSpan EndTime { get; set; }

        [Column("days")]
        public string Days { get; set; } = "";

        [Column("label")]
        public string? Label { get; set; }
    }
}
