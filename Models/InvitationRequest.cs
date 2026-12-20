namespace fyp2.Models;

public record InvitationRequest(int RequesterId, int InviteeId, double RadiusKm = 5);
