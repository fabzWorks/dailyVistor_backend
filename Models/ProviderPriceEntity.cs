using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models
{
    // Database table "ProviderPrice" ka naqsha. Har property = ek column.
    [Table("ProviderPrice")]
    public class ProviderPriceEntity
    {
        [Key] [Column("price_id")]
        public int PriceId { get; set; }

        [Column("provider_id")]
        public int ProviderId { get; set; }

        [Column("product_id")]
        public int ProductId { get; set; }

        [Column("price")]
        public decimal Price { get; set; }
    }
}
