using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

// Har user ka payable / receivable aur payment history (read only).
[ApiController, Route("api/ledger")]
public class LedgerController(AppDbContext db, PaymentController payments) : ControllerBase
{
    public class Row
    {
        public int Id { get; set; }
        public string Person { get; set; } = "";
        public decimal Amount { get; set; }
        public string Note { get; set; } = "";
        public bool Pays { get; set; }
        public string Kind { get; set; } = "";
        public string State { get; set; } = "";
    }

    [HttpGet("{userId:int}")]
    public async Task<IActionResult> Get(int userId)
    {
        // Pays = true: this user owes the money. Person is the other side.
        var subs = await db.Database.SqlQuery<Row>($@"SELECT s.subscription_id AS Id, IF(s.resident_id={userId}, pu.user_name, r.user_name) AS Person,
            0.0 AS Amount, CONCAT(sv.service, ' - ', s.billing_cycle) AS Note, s.resident_id={userId} AS Pays, 'SUB' AS Kind, COALESCE(s.payment_request_status,'NONE') AS State
            FROM Subscription s JOIN ServiceProvider p ON p.provider_id=s.provider_id JOIN Service sv ON sv.service_id=s.service_id
            JOIN `User` r ON r.user_id=s.resident_id JOIN `User` pu ON pu.user_id=p.user_id
            LEFT JOIN ServiceRequest q ON q.request_id=s.request_id
            WHERE (s.resident_id={userId} OR p.user_id={userId}) AND COALESCE(q.request_type,'')<>'ONE_TIME'").ToListAsync();
        foreach (var row in subs)
            row.Amount = (await payments.GetUnpaidSummaryPayment(row.Id))?.UnpaidAmount ?? 0;

        var orders = await db.Database.SqlQuery<Row>($@"SELECT q.request_id AS Id, IF(q.resident_id={userId}, pu.user_name, r.user_name) AS Person,
            COALESCE(q.total_amount,0) AS Amount,
            CONCAT('Order #', q.request_id, ' ', DATE_FORMAT(q.start_date,'%d %b'), IF(q.payment_status='PAID_PENDING_CONFIRMATION', ' (cash confirm pending)', '')) AS Note,
            q.resident_id={userId} AS Pays, 'ORDER' AS Kind, q.payment_status AS State
            FROM ServiceRequest q JOIN ServiceProvider p ON p.provider_id=q.provider_id
            JOIN `User` r ON r.user_id=q.resident_id JOIN `User` pu ON pu.user_id=p.user_id
            WHERE (q.resident_id={userId} OR p.user_id={userId}) AND q.request_type='ONE_TIME'
            AND q.status IN ('DELIVERED','COMPLETED') AND q.payment_status<>'PAID'").ToListAsync();

        var history = await db.Database.SqlQuery<Row>($@"SELECT x.Id, IF(x.resident_id={userId}, pu.user_name, r.user_name) AS Person, x.Amount,
            CONCAT(DATE_FORMAT(x.paid_at,'%d %b %Y'), ' - ', x.Note) AS Note, x.resident_id={userId} AS Pays, '' AS Kind, '' AS State
            FROM (SELECT h.history_id AS Id, s.resident_id, s.provider_id, h.amount AS Amount, h.paid_at, h.period AS Note
                    FROM PaymentHistory h JOIN Subscription s ON s.subscription_id=h.subscription_id
                    WHERE NOT EXISTS (SELECT 1 FROM ServiceRequest o WHERE o.request_id=s.request_id AND o.request_type='ONE_TIME')
                  UNION ALL SELECT request_id, resident_id, provider_id, COALESCE(total_amount,0), COALESCE(paid_at, created_at), CONCAT('Order #', request_id)
                    FROM ServiceRequest WHERE request_type='ONE_TIME' AND payment_status='PAID') x
            JOIN ServiceProvider p ON p.provider_id=x.provider_id JOIN `User` r ON r.user_id=x.resident_id JOIN `User` pu ON pu.user_id=p.user_id
            WHERE x.resident_id={userId} OR p.user_id={userId} ORDER BY x.paid_at DESC LIMIT 100").ToListAsync();

        return Ok(new { Dues = subs.Concat(orders).Where(row => row.Amount > 0), History = history });
    }
}
