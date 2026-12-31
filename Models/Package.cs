using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Package")]
public sealed class PackageOpt
{
    [Key]
    [Column("Package_id")]
    public int Package_id { get; set; }

    [Column("Package")]
    public string Package{ get; set; } = string.Empty;
}
