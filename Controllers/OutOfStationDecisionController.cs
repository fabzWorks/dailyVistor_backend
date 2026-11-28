using Dapper;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace fyp2.Controllers;

[ApiController]
[Route("api/outofstation")]
public class OutOfStationDecisionController : ControllerBase
{
    private readonly SqlConnectionFactory _db;
    public OutOfStationDecisionController(SqlConnectionFactory db) => _db = db;

    [HttpGet("{oosId:int}/decisions")]
    public async Task<IActionResult> GetDecisions(int oosId)
    {
        using IDbConnection c = _db.CreateConnection();
        return Ok(await c.QueryAsync(@"SELECT decision_id AS DecisionId,oos_id AS OosId,subscription_id AS SubscriptionId,
service_date AS ServiceDate,action AS Action,alternate_id AS AlternateId,alt.name AS AlternateName,notes AS Notes
FROM OutOfStationDecision d LEFT JOIN Alternate alt ON alt.alternate_id=d.alternate_id
WHERE d.oos_id=@oosId ORDER BY service_date,subscription_id;", new { oosId }));
    }

    [HttpPut("{oosId:int}/decisions")]
    public async Task<IActionResult> SaveDecisions(int oosId, [FromBody] SaveDecisionsDto dto)
    {
        using IDbConnection c = _db.CreateConnection();
        c.Open(); using var tx = c.BeginTransaction();
        var owns = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM OutOfStation WHERE oos_id=@oosId AND user_id=@userId AND status='ACTIVE'", new { oosId, dto.UserId }, tx);
        if (owns == 0) return NotFound(new { message = "Active Out of Station record not found." });
        await c.ExecuteAsync("DELETE FROM OutOfStationDecision WHERE oos_id=@oosId", new { oosId }, tx);
        foreach (var item in dto.Decisions)
        {
            if (item.Action is not ("SKIP" or "ALTERNATE")) return BadRequest(new { message = "Action must be SKIP or ALTERNATE." });
            var validSubscription = await c.ExecuteScalarAsync<int>(@"SELECT COUNT(*) FROM OutOfStation o
JOIN Subscription s ON s.subscription_id=@subscriptionId AND s.resident_id=o.user_id
WHERE o.oos_id=@oosId AND @serviceDate BETWEEN o.start_date AND o.end_date", new { oosId, subscriptionId=item.SubscriptionId, serviceDate=item.ServiceDate }, tx);
            if (validSubscription == 0) return BadRequest(new { message = "Selected service does not belong to this resident or date range." });
            if (item.Action == "ALTERNATE")
            {
                if (item.AlternateId is null) return BadRequest(new { message = "Choose an accepted alternate for alternate delivery." });
                var validAlternate = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Alternate WHERE alternate_id=@alternateId AND user_id=@userId AND user_role='RESIDENT' AND status='ACTIVE'", new { alternateId=item.AlternateId, dto.UserId }, tx);
                if (validAlternate == 0) return BadRequest(new { message = "Selected alternate is not in your accepted alternate list." });
            }
            await c.ExecuteAsync(@"INSERT INTO OutOfStationDecision(oos_id,subscription_id,service_date,action,alternate_id,notes)
VALUES(@oosId,@subscriptionId,@serviceDate,@action,@alternateId,@notes)
ON DUPLICATE KEY UPDATE action=VALUES(action),alternate_id=VALUES(alternate_id),notes=VALUES(notes);", new {
                oosId, subscriptionId=item.SubscriptionId, serviceDate=item.ServiceDate, action=item.Action,
                alternateId=item.AlternateId, notes=item.Notes
            }, tx);
        }
        tx.Commit(); return Ok(new { message="Per-service Out of Station decisions saved.", count=dto.Decisions.Count });
    }

    public sealed record SaveDecisionsDto(int UserId, List<DecisionItemDto> Decisions);
    public sealed record DecisionItemDto(int SubscriptionId, DateTime ServiceDate, string Action, int? AlternateId, string? Notes);
}
