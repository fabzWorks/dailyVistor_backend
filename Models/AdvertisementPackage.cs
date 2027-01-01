using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace fyp2.Models;

[Table("AdvertisementPackagePurchase")]
public sealed class AdvertisementPackagePurchase
{
    [Key, Column("purchase_id")]
    public int PurchaseId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [MaxLength(36), Column("purchase_key")]
    public string PurchaseKey { get; set; } = "";

    [Column("package_name")]
    public string PackageName { get; set; } = "";

    [Column("cost", TypeName = "decimal(10,2)")]
    public decimal Cost { get; set; }

    [Column("impression_limit")]
    public int ImpressionLimit { get; set; }

    [Column("coverage_radius_km")]
    public int CoverageRadiusKm { get; set; }

    [Column("impressions_used")]
    public int ImpressionsUsed { get; set; }

    [Column("active")]
    public bool Active { get; set; }

    [Column("purchased_at")]
    public DateTime PurchasedAt { get; set; }
}

[Table("AdvertisementImpression")]
public sealed class AdvertisementImpression
{
    [Key, Column("impression_id")]
    public long ImpressionId { get; set; }

    [Column("purchase_id")]
    public int PurchaseId { get; set; }

    [Column("provider_id")]
    public int ProviderId { get; set; }

    [Column("resident_id")]
    public int ResidentId { get; set; }

    [MaxLength(36), Column("search_key")]
    public string SearchKey { get; set; } = "";
}
