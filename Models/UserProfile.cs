using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace fyp2.Models;

[Table("User")]
public sealed class UserProfile
{
    [Key]
    [Column("user_id")]
    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [Column("user_name")]
    [JsonPropertyName("user_name")]
    public string UserName { get; set; } = string.Empty;

    [Column("user_email")]
    [JsonPropertyName("user_email")]
    public string UserEmail { get; set; } = string.Empty;

    [Column("user_password")]
    [JsonIgnore]
    public string UserPassword { get; set; } = string.Empty;

    [Column("gender")]
    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [Column("contact_no")]
    [JsonPropertyName("contact_no")]
    public string? ContactNo { get; set; }

    [Column("role")]
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [Column("user_image")]
    [JsonPropertyName("user_image")]
    public string? UserImage { get; set; }

    [Column("alert_radius_meters")]
    [JsonPropertyName("alert_radius_meters")]
    public int? AlertRadiusMeters { get; set; }

    [Column("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }
}
