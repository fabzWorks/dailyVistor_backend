using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("Product")]
public sealed class Product
{
    [Key]
    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("service_id")]
    public int ServiceId { get; set; }

    [Column("product_name")]
    public string ProductName { get; set; } = string.Empty;

    [Column("unit")]
    public string Unit { get; set; } = string.Empty;

    [Column("language")]
    public string? Language { get; set; }
}
