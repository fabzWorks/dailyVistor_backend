using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "Product" ka naqsha. Har property = ek column.
    [Table("Product")]
    public class ProductEntity
    {
        [Key] [Column("product_id")]
        public int ProductId { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("product_name")]
        public string ProductName { get; set; } = "";

        [Column("unit")]
        public string Unit { get; set; } = "";

        [Column("language")]
        public string? Language { get; set; }
    }
}
