using System.ComponentModel.DataAnnotations;

namespace fyp2.Models;

public sealed class CreateRecommendationRequest
{
    [Range(1, int.MaxValue)]
    public int SenderUserId { get; set; }

    [Range(1, int.MaxValue)]
    public int RecipientAlternateId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProviderId { get; set; }

    [MaxLength(255)]
    public string? Message { get; set; }
}
