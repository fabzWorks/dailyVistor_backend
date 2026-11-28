using Dapper;
using fyp2.Data;
using fyp2.Repositories;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace fyp2.Controllers;

[ApiController]
[Route("api/alternate-workflow")]
public class AlternateWorkflowController : ControllerBase
{
    private readonly SqlConnectionFactory _db;
    private readonly ServiceProviderRepository _providers;
    public AlternateWorkflowController(SqlConnectionFactory db, ServiceProviderRepository providers) { _db = db; _providers = providers; }

    // PROVIDERS: the other registered providers (real rows in the User table) who live INSIDE this provider's own
    // service radius. Same-service providers come first (a milkman can only cover a milkman's route).
    [HttpGet("nearby-providers/{userId:int}")]
    public async Task<IActionResult> NearbyProviders(int userId)
    {
        return Ok(await _providers.GetNearbyProvidersForAlternate(userId));
    }

    // Residents with a saved address, ordered by real distance from the current user's address.
    [HttpGet("nearby/{userId:int}")]
    public async Task<IActionResult> Nearby(int userId, [FromQuery] double radiusKm = 5)
    {
        using IDbConnection c = _db.CreateConnection();
        const string sql = @"
SELECT u.user_id AS UserId, u.user_name AS Name, u.contact_no AS Phone,
       CONCAT_WS(', ', a.address_line, a.area, a.city) AS Address,
       i.status AS InvitationStatus,
       ROUND(6371 * 2 * ASIN(SQRT(POWER(SIN(RADIANS(a.latitude - me.latitude)/2),2) + COS(RADIANS(me.latitude))*COS(RADIANS(a.latitude))*POWER(SIN(RADIANS(a.longitude-me.longitude)/2),2))),2) AS DistanceKm
FROM `User` me
JOIN Address mine ON mine.user_id=me.user_id
JOIN Address a ON a.city=mine.city
JOIN `User` u ON u.user_id=a.user_id AND u.role='RESIDENT' AND u.user_id<>me.user_id
LEFT JOIN AlternateInvitation i ON i.requester_id=me.user_id AND i.invitee_id=u.user_id
WHERE me.user_id=@userId
GROUP BY u.user_id, u.user_name, u.contact_no, a.address_line, a.area, a.city, a.latitude, a.longitude, mine.latitude, mine.longitude, i.status
HAVING DistanceKm <= @radiusKm
ORDER BY DistanceKm LIMIT 50;";
        return Ok(await c.QueryAsync(sql, new { userId, radiusKm }));
    }

    [HttpPost("invitations")]
    public async Task<IActionResult> Invite([FromBody] InviteDto dto)
    {
        if (dto.RequesterId == dto.InviteeId) return BadRequest(new { message = "You cannot invite yourself." });
        using IDbConnection c = _db.CreateConnection();
        // Both accounts must be registered users of the SAME kind: resident <-> resident, or provider <-> provider.
        var roles = (await c.QueryAsync<string>("SELECT DISTINCT role FROM `User` WHERE user_id IN (@RequesterId,@InviteeId);", dto)).ToList();
        int found = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM `User` WHERE user_id IN (@RequesterId,@InviteeId);", dto);
        if (found != 2 || roles.Count != 1) return BadRequest(new { message = "Both accounts must be registered users with the same role (resident-resident or provider-provider)." });

        if (roles[0] == "PROVIDER")
        {
            // a provider can only invite providers that are inside HIS service radius
            var inRadius = (await _providers.GetNearbyProvidersForAlternate(dto.RequesterId)).Any(x => (int)x.UserId == dto.InviteeId);
            if (!inRadius) return BadRequest(new { message = "This provider is outside your service radius." });
        }
        await c.ExecuteAsync(@"INSERT INTO AlternateInvitation(requester_id,invitee_id,status,created_at)
VALUES(@RequesterId,@InviteeId,'PENDING',NOW())
ON DUPLICATE KEY UPDATE status=IF(status='REJECTED','PENDING',status), created_at=NOW();", dto);
        var id = await c.ExecuteScalarAsync<int>("SELECT invitation_id FROM AlternateInvitation WHERE requester_id=@RequesterId AND invitee_id=@InviteeId", dto);
        await c.ExecuteAsync(@"INSERT INTO Notification(user_id,title,message,type,is_read,created_at)
VALUES(@InviteeId,'Alternate invitation',CONCAT((SELECT user_name FROM `User` WHERE user_id=@RequesterId),' wants you to be their trusted alternate.'),'ALTERNATE',0,NOW());", dto);
        return Ok(new { invitationId = id, status = "PENDING" });
    }

    [HttpGet("invitations/{userId:int}")]
    public async Task<IActionResult> Invitations(int userId)
    {
        using IDbConnection c = _db.CreateConnection();
        return Ok(await c.QueryAsync(@"SELECT i.invitation_id AS InvitationId,i.requester_id AS RequesterId,i.invitee_id AS InviteeId,
 i.status AS Status,i.created_at AS CreatedAt,u.user_name AS RequesterName,u.contact_no AS RequesterPhone
FROM AlternateInvitation i JOIN `User` u ON u.user_id=i.requester_id
WHERE i.invitee_id=@userId OR i.requester_id=@userId ORDER BY i.created_at DESC;", new { userId }));
    }

    [HttpPut("invitations/{id:int}/respond")]
    public async Task<IActionResult> Respond(int id, [FromBody] InvitationResponseDto dto)
    {
        if (dto.Status is not ("ACCEPTED" or "REJECTED")) return BadRequest(new { message = "Status must be ACCEPTED or REJECTED." });
        using IDbConnection c = _db.CreateConnection();
        c.Open(); using var tx = c.BeginTransaction();
        var invitation = await c.QuerySingleOrDefaultAsync<InviteRow>("SELECT invitation_id InvitationId,requester_id RequesterId,invitee_id InviteeId,status Status FROM AlternateInvitation WHERE invitation_id=@id AND invitee_id=@userId FOR UPDATE", new { id, dto.UserId }, tx);
        if (invitation is null) return NotFound(new { message = "Invitation not found." });
        if (invitation.Status != "PENDING") return BadRequest(new { message = "This invitation has already been answered." });
        await c.ExecuteAsync("UPDATE AlternateInvitation SET status=@status,responded_at=NOW() WHERE invitation_id=@id", new { status=dto.Status, id }, tx);
        if (dto.Status == "ACCEPTED")
        {
            // Both users become each other's alternate. The address and (for providers) the service are copied from the real profile.
            const string addAlternate = @"
INSERT INTO Alternate(user_id,user_role,name,phone,address,location_note,alternate_type,status)
SELECT @ownerId, u.role, u.user_name, COALESCE(u.contact_no,''),
       LEFT(CONCAT_WS(', ', a.address_line, a.area, a.city), 255),
       (SELECT LEFT(s.service,100) FROM ServiceProvider sp JOIN Service s ON s.service_id=sp.service_id WHERE sp.user_id=u.user_id),
       IF(u.role='PROVIDER','COLLEAGUE','NEIGHBOUR'),'ACTIVE'
FROM `User` u
LEFT JOIN Address a ON a.address_id=(SELECT MAX(address_id) FROM Address WHERE user_id=u.user_id)
WHERE u.user_id=@otherId
  AND NOT EXISTS(SELECT 1 FROM Alternate x WHERE x.user_id=@ownerId AND x.name=u.user_name AND x.phone=COALESCE(u.contact_no,''));";
            await c.ExecuteAsync(addAlternate, new { ownerId = invitation.RequesterId, otherId = invitation.InviteeId }, tx);
            await c.ExecuteAsync(addAlternate, new { ownerId = invitation.InviteeId, otherId = invitation.RequesterId }, tx);
        }
        await c.ExecuteAsync(@"INSERT INTO Notification(user_id,title,message,type,is_read,created_at)
VALUES(@requesterId,'Alternate invitation update',CONCAT((SELECT user_name FROM `User` WHERE user_id=@inviteeId),' ',LOWER(@status),' your alternate invitation.'),'ALTERNATE',0,NOW());", new { requesterId=invitation.RequesterId, inviteeId=invitation.InviteeId, status=dto.Status }, tx);
        tx.Commit(); return Ok(new { message = dto.Status == "ACCEPTED" ? "Invitation accepted. Both users are now alternates." : "Invitation rejected.", status=dto.Status });
    }

    private sealed class InviteRow { public int InvitationId {get;set;} public int RequesterId {get;set;} public int InviteeId {get;set;} public string Status {get;set;} = ""; }
    public sealed record InviteDto(int RequesterId,int InviteeId);
    public sealed record InvitationResponseDto(int UserId,string Status);
}
