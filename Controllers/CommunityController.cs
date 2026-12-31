using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

// Complaints, holidays, emergency contact and delivery photos.
[ApiController, Route("api/community")]
public class CommunityController(AppDbContext db) : ControllerBase
{
    public class Sub { public int Id { get; set; } public string Label { get; set; } = ""; public string? Contact { get; set; } }
    public class Item { public int Id { get; set; } public string Title { get; set; } = ""; public string? Text { get; set; } public string? Photo { get; set; } public string? Status { get; set; } }
    public record Input(int UserId, int SubscriptionId, string? Text, string? Photo, string? Name, string? Phone, DateTime? Start, DateTime? End, string? Status);

    [HttpGet("{userId:int}")]
    public async Task<IActionResult> Get(int userId) => Ok(new
    {
        Subscriptions = await db.Database.SqlQuery<Sub>($@"SELECT s.subscription_id AS Id, CONCAT(sv.service, ' - ', IF(p.user_id={userId}, r.user_name, pu.user_name)) AS Label,
            IF(p.user_id={userId}, CONCAT(e.name, ' ', e.phone), NULL) AS Contact
            FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id JOIN Service sv ON sv.service_id=s.service_id
            JOIN `User` r ON r.user_id=s.resident_id JOIN `User` pu ON pu.user_id=p.user_id LEFT JOIN EmergencyContact e ON e.user_id=s.resident_id
            WHERE s.status='ACTIVE' AND (s.resident_id={userId} OR p.user_id={userId})").ToListAsync(),
        Complaints = await db.Database.SqlQuery<Item>($@"SELECT c.complaint_id AS Id, CONCAT(r.user_name, ' / ', pu.user_name) AS Title, c.description AS Text, c.photo AS Photo, c.status AS Status
            FROM Complaint c JOIN Subscription s ON s.subscription_id=c.subscription_id JOIN ServiceProvider p ON p.provider_id=s.provider_id
            JOIN `User` r ON r.user_id=s.resident_id JOIN `User` pu ON pu.user_id=p.user_id
            WHERE s.resident_id={userId} OR p.user_id={userId} ORDER BY c.complaint_id DESC LIMIT 20").ToListAsync(),
        Proofs = await db.Database.SqlQuery<Item>($@"SELECT d.proof_id AS Id, DATE_FORMAT(d.delivered_at, '%d %b %Y %h:%i %p') AS Title, NULL AS Text, d.photo AS Photo, NULL AS Status
            FROM DeliveryProof d JOIN Subscription s ON s.subscription_id=d.subscription_id JOIN ServiceProvider p ON p.provider_id=s.provider_id
            WHERE s.resident_id={userId} OR p.user_id={userId} ORDER BY d.proof_id DESC LIMIT 10").ToListAsync()
    });

    [HttpGet("holidays/{userId:int}")]
    public async Task<IActionResult> Holidays(int userId) => Ok(await db.Database.SqlQuery<Item>($@"SELECT h.holiday_id AS Id, pu.user_name AS Title,
        CONCAT(DATE_FORMAT(h.start_date,'%d %b'), ' - ', DATE_FORMAT(h.end_date,'%d %b'), ': ', h.reason) AS Text, NULL AS Photo, NULL AS Status
        FROM ProviderHoliday h JOIN ServiceProvider p ON p.provider_id=h.provider_id JOIN `User` pu ON pu.user_id=p.user_id
        WHERE h.end_date>=CURDATE() AND (p.user_id={userId} OR EXISTS (SELECT 1 FROM Subscription s WHERE s.provider_id=p.provider_id AND s.resident_id={userId} AND s.status='ACTIVE'))
        ORDER BY h.start_date").ToListAsync());

    [HttpGet("holiday-dates/{subscriptionId:int}")]
    public async Task<IActionResult> HolidayDates(int subscriptionId)
    {
        var ranges = await db.Database.SqlQuery<Range>($"SELECT h.start_date AS Start, h.end_date AS End FROM ProviderHoliday h JOIN Subscription s ON s.provider_id=h.provider_id WHERE s.subscription_id={subscriptionId}").ToListAsync();
        return Ok(ranges.SelectMany(r => Enumerable.Range(0, (r.End - r.Start).Days + 1).Select(n => r.Start.AddDays(n).ToString("yyyy-MM-dd"))));
    }

    public class Range { public DateTime Start { get; set; } public DateTime End { get; set; } }

    [HttpPost("complaint")]
    public async Task<IActionResult> Complaint(Input i)
    {
        if (string.IsNullOrWhiteSpace(i.Text) || i.Text.Length > 500) return Bad("Write a complaint (max 500 characters).");
        var n = await db.Database.ExecuteSqlAsync($"INSERT INTO Complaint (subscription_id, description, photo) SELECT subscription_id, {i.Text}, {i.Photo} FROM Subscription WHERE subscription_id={i.SubscriptionId} AND resident_id={i.UserId}");
        if (n == 0) return Bad("Subscription not found.");
        await db.Database.ExecuteSqlAsync($"INSERT INTO Notification (user_id, title, message, type) SELECT p.user_id, 'New complaint', {i.Text}, 'REQUEST' FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id WHERE s.subscription_id={i.SubscriptionId}");
        return Ok();
    }

    [HttpPut("complaint/{id:int}")]
    public async Task<IActionResult> SetStatus(int id, Input i)
    {
        if (i.Status is not ("IN_PROGRESS" or "RESOLVED")) return Bad("Invalid status.");
        var n = await db.Database.ExecuteSqlAsync($"UPDATE Complaint c JOIN Subscription s ON s.subscription_id=c.subscription_id JOIN ServiceProvider p ON p.provider_id=s.provider_id SET c.status={i.Status} WHERE c.complaint_id={id} AND p.user_id={i.UserId}");
        return n == 0 ? Bad("Complaint not found.") : Ok();
    }

    [HttpPost("contact")]
    public async Task<IActionResult> Contact(Input i)
    {
        if (string.IsNullOrWhiteSpace(i.Name) || string.IsNullOrWhiteSpace(i.Phone) || i.Name.Length > 100 || i.Phone.Length > 20) return Bad("Enter a valid name and phone.");
        await db.Database.ExecuteSqlAsync($"REPLACE INTO EmergencyContact (user_id, name, phone) VALUES ({i.UserId}, {i.Name}, {i.Phone})");
        return Ok();
    }

    [HttpPost("holiday")]
    public async Task<IActionResult> Holiday(Input i)
    {
        if (i.Start is null || i.End is null || i.End < i.Start || (i.End.Value - i.Start.Value).TotalDays > 60 || string.IsNullOrWhiteSpace(i.Text) || i.Text.Length > 200) return Bad("Enter valid dates and a reason.");
        var n = await db.Database.ExecuteSqlAsync($"INSERT INTO ProviderHoliday (provider_id, start_date, end_date, reason) SELECT provider_id, {i.Start}, {i.End}, {i.Text} FROM ServiceProvider WHERE user_id={i.UserId}");
        if (n == 0) return Bad("Provider not found.");
        // Holiday ke din attendance mein skipped save hote hain, is liye bill nahi bante.
        for (var day = i.Start.Value.Date; day <= i.End.Value.Date; day = day.AddDays(1))
            await db.Database.ExecuteSqlAsync($@"INSERT INTO Attendance (subscription_id, attendance_date, status, marked_by, is_skipped, notes)
                SELECT s.subscription_id, {day}, 'OUT_OF_STATION', 'PROVIDER', 1, 'Holiday' FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id
                WHERE p.user_id={i.UserId} AND s.status='ACTIVE'
                ON DUPLICATE KEY UPDATE status=IF(status='PRESENT', status, 'OUT_OF_STATION'), is_skipped=IF(status='PRESENT', is_skipped, 1)");
        var message = $"Closed {i.Start:dd MMM} to {i.End:dd MMM}: {i.Text}";
        await db.Database.ExecuteSqlAsync($"INSERT INTO Notification (user_id, title, message, type) SELECT DISTINCT s.resident_id, 'Provider holiday', {message}, 'VISIT' FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id WHERE p.user_id={i.UserId} AND s.status='ACTIVE'");
        return Ok();
    }

    [HttpPost("proof")]
    public async Task<IActionResult> Proof(Input i)
    {
        if (string.IsNullOrEmpty(i.Photo)) return Bad("Choose a photo.");
        var n = await db.Database.ExecuteSqlAsync($"INSERT INTO DeliveryProof (subscription_id, photo, delivered_at) SELECT s.subscription_id, {i.Photo}, NOW() FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id WHERE s.subscription_id={i.SubscriptionId} AND p.user_id={i.UserId}");
        return n == 0 ? Bad("Subscription not found.") : Ok();
    }

    private BadRequestObjectResult Bad(string message) => BadRequest(new { message });
}
