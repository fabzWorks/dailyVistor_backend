// Time-away plan, coverage response aur cancellation ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: OutOfStationController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 🏖️ OUT OF STATION CONTROLLER (/api/outofstation)
    // Endpoints for resident vacations (Pause or Alternate) & provider leave
    [ApiController]
    [Route("api/[controller]")]
    public partial class OutOfStationController : ControllerBase
    {

        // SEARCH ID: BACKEND_OUT_OF_STATION_CONTROLLER_OUT_OF_STATION_CONTROLLER_OUT_OF_STATION_CONTROLLER
        private readonly AppDbContext _context;

        public OutOfStationController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_OUT_OF_STATION_CONTROLLER_OUT_OF_STATION_CONTROLLER_OUT_OF_STATION_CONTROLLER

        // 📌 WHAT THIS ENDPOINT DOES: Gets active vacation periods for a user.
        // 🔗 ROUTE: GET /api/outofstation/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of vacation dates and assigned alternates.
        // 📱 USED IN SCREEN: Resident Schedule & Home (ResidentScheduleView, ResidentHomeView) & Visitor Schedule & Home (VisitorScheduleView, VisitorHomeView)
        // SEARCH ID: OOS_DATA_RELOAD
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var list = await GetByUserOutOfStationRequest(userId);
            return Ok(list);
        }
        // SEARCH ID: OOS_DATA_RELOAD

        // 📌 WHAT THIS ENDPOINT DOES: Sets vacation dates and chooses Pause or Alternate.
        // 🔗 ROUTE: POST /api/outofstation
        // 📥 INPUTS: userId, userRole, startDate, endDate, action ('PAUSE'/'ALTERNATE'), alternateId, subscriptionId.
        // 💾 SAVES: Writes to OutOfStation table (per-subscription when subscriptionId is provided).
        // 📤 RETURNS: The new oosId.
        // 📱 USED IN SCREEN: Resident Schedule -> Out of Station Modal & Visitor Schedule -> Set Out of Station Modal
        // SEARCH ID: OOS_API_CALL
        // RELATED SEARCH ID: OOS_DATABASE_SAVE
        [HttpPost]
        // Dates aur delivery decisions parh kar time-away plan repository ko save karne deta hai.
        public async Task<IActionResult> Create(
            int userId,
            string userRole,
            DateTime startDate,
            DateTime endDate,
            string action = "PAUSE",
            int? alternateId = null,
            int? subscriptionId = null)
        {
            try
            {
                int oosId = await InsertOutOfStationRequest(userId, userRole, startDate, endDate, action, alternateId, subscriptionId);
                if (oosId <= 0)
                {
                    return BadRequest(new { message = "Could not activate Out of Station. Please verify dates and ensure a valid connected alternate is assigned." });
                }
                return Ok(new { message = "Out of Station saved successfully!", oosId });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: OOS_API_CALL
        // RELATED SEARCH ID: OOS_DATABASE_SAVE

        // 📌 WHAT THIS ENDPOINT DOES: Responds (Accept/Decline) to an out-of-station request.
        // 🔗 ROUTE: POST /api/outofstation/respond
        // 📥 INPUTS: oosId, alternateUserId, action ('ACCEPT'/'DECLINE').
        // 📱 USED IN SCREEN: Resident Notifications & Visitor Notifications -> Accept / Decline Out of Station Coverage Request
        // SEARCH ID: OOS_REQUEST_ACCEPT
        // RELATED SEARCH ID: OOS_REQUEST_REJECT
        [HttpPost("respond")]
        public async Task<IActionResult> Respond(int oosId, int alternateUserId, string action)
        {
            var result = await RespondOutOfStationRequest(oosId, alternateUserId, action);
            if (result.success == false)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
        // SEARCH ID: OOS_REQUEST_ACCEPT
        // RELATED SEARCH ID: OOS_REQUEST_REJECT

        // 📌 WHAT THIS ENDPOINT DOES: Cancels a vacation period.
        // 🔗 ROUTE: DELETE /api/outofstation/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Marks status as 'CANCELLED' in OutOfStation table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Resident & Visitor Home/Schedule -> Cancel / Resume Services Button
        // SEARCH ID: OOS_CANCEL
        [HttpDelete("{id}")]
        public async Task<IActionResult> Cancel(int id, int userId)
        {
            int affected = await CancelOutOfStationRequest(id, userId);
            if (affected <= 0)
            {
                return BadRequest(new { message = "Could not cancel Out of Station period or record not found" });
            }
            return Ok(new { message = "Out of Station period cancelled" });
        }
        // SEARCH ID: OOS_CANCEL

        // SEARCH ID: OOS_NOTIFICATION_SEND
        [HttpGet("delegations/{userId:int}")]
        public async Task<IActionResult> GetDelegations(int userId) =>
            Ok(await GetDelegationsOutOfStationRequest(userId));
        // SEARCH ID: OOS_NOTIFICATION_SEND

        // 📱 USED IN SCREEN: Automatic Expiration on Home, Schedule & Out of Station Loads
        private async Task ExpireOldOutOfStation()
        {
            try
            {
                await _context.OutOfStationPeriods
                    .Where(row => new[] { "ACTIVE", "PENDING" }.Contains(row.Status) && row.EndDate < _context.Clock.Today)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Status, "EXPIRED"));
            }
            catch { }
        }

        // 📱 USED IN SCREEN: Resident Schedule/Home & Visitor Schedule/Home (Active OOS Banner & Per-Subscription Decisions)
        private async Task<IEnumerable<dynamic>> GetByUserOutOfStationRequest(int userId)
        {
            await ExpireOldOutOfStation();

            var rawList = ((IEnumerable<dynamic>)await _context.OutOfStationPeriods
                .Where(row => row.UserId == userId)
                .OrderByDescending(row => row.StartDate)
                .ThenByDescending(row => row.OosId)
                .Select(row => new
                {
                    oos_id = row.OosId,
                    user_id = row.UserId,
                    user_role = row.UserRole,
                    subscription_id = row.SubscriptionId,
                    start_date = row.StartDate,
                    end_date = row.EndDate,
                    action = row.Action,
                    alternate_id = row.AlternateId,
                    alternate_user_id = row.AlternateUserId,
                    status = row.Status,
                    created_at = row.CreatedAt
                })
                .ToListAsync()).ToList();

            var result = new List<dynamic>();

            foreach (var item in rawList)
            {
                int? altId = item.alternate_id != null ? (int?)item.alternate_id : null;
                int? subId = item.subscription_id != null ? (int?)item.subscription_id : null;
                string altName = "";
                string altPhone = "";
                string serviceName = "";
                string providerName = "";
                string residentName = "";

                if (altId.HasValue)
                {
                    var alt = (dynamic?)await _context.Alternates
                        .Where(row => row.AlternateId == altId.Value)
                        .Select(row => new { name = row.Name, phone = row.Phone })
                        .FirstOrDefaultAsync();

                    if (alt != null)
                    {
                        altName = (string)(alt.name ?? "");
                        altPhone = (string)(alt.phone ?? "");
                    }
                }

                if (subId.HasValue)
                {
                    var subInfo = (dynamic?)await (from s in _context.Subscriptions
                    from srv in _context.Services.Where(srv => s.ServiceId == srv.ServiceId).DefaultIfEmpty()
                    from sp in _context.ServiceProviders.Where(sp => s.ProviderId == sp.ProviderId).DefaultIfEmpty()
                    from pu in _context.Users.Where(pu => sp.UserId == pu.UserId).DefaultIfEmpty()
                    from ru in _context.Users.Where(ru => s.ResidentId == ru.UserId).DefaultIfEmpty()
                    where s.SubscriptionId == subId.Value
                    select new { ServiceName = srv.Service, ProviderName = pu.UserName, ResidentName = ru.UserName })
                        .FirstOrDefaultAsync();

                    if (subInfo != null)
                    {
                        serviceName = (string)(subInfo.ServiceName ?? "");
                        providerName = (string)(subInfo.ProviderName ?? "");
                        residentName = (string)(subInfo.ResidentName ?? "");
                    }
                }

                result.Add(new
                {
                    OosId = (int)item.oos_id,
                    UserId = (int)item.user_id,
                    UserRole = (string)(item.user_role ?? "RESIDENT"),
                    SubscriptionId = subId,
                    ServiceName = serviceName,
                    ProviderName = providerName,
                    ResidentName = residentName,
                    StartDate = Convert.ToDateTime(item.start_date).ToString("yyyy-MM-dd"),
                    EndDate = Convert.ToDateTime(item.end_date).ToString("yyyy-MM-dd"),
                    Action = (string)(item.action ?? "PAUSE"),
                    AlternateId = altId,
                    AlternateName = altName,
                    AlternatePhone = altPhone,
                    Status = (string)(item.status ?? "ACTIVE"),
                    CreatedAt = item.created_at
                });
            }

            return result;
        }

        // 📱 USED IN SCREEN: Resident & Visitor Home/Schedule -> Cancel Out of Station & Notify Affected Users
        private async Task<int> CancelOutOfStationRequest(int oosId, int userId)
        {

            // Fetch target rows before cancelling so we notify the right counterparties
            var targetRows = ((IEnumerable<dynamic>)await _context.OutOfStationPeriods
                .Where(row => (row.OosId == oosId || (oosId == 0 && new[] { "ACTIVE", "PENDING" }.Contains(row.Status))) && row.UserId == userId && new[] { "ACTIVE", "PENDING" }.Contains(row.Status))
                .Select(row => new
                {
                    oos_id = row.OosId,
                    user_role = row.UserRole,
                    subscription_id = row.SubscriptionId,
                    alternate_user_id = row.AlternateUserId,
                    action = row.Action
                })
                .ToListAsync()).ToList();

            int affected = await _context.OutOfStationPeriods
                .Where(row => (row.OosId == oosId || (oosId == 0 && new[] { "ACTIVE", "PENDING" }.Contains(row.Status))) && row.UserId == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "CANCELLED"));

            try
            {
                string requesterName = await _context.Users
                    .Where(row => row.UserId == userId)
                    .Select(row => row.UserName)
                    .FirstOrDefaultAsync() ?? "User";

                var notifiedUserIds = new HashSet<int>();

                foreach (var row in targetRows)
                {
                    string role = ((string)(row.user_role ?? "RESIDENT")).ToUpperInvariant();
                    int? subId = row.subscription_id != null ? (int?)row.subscription_id : null;
                    int? altUid = row.alternate_user_id != null ? (int?)row.alternate_user_id : null;

                    if (altUid.HasValue && altUid.Value > 0 && notifiedUserIds.Add(altUid.Value))
                    {
                        string altMsg = $"{requesterName} cancelled their Out of Station arrangement.";
                        {
                            var model = new Notification
                            {
                                UserId = altUid.Value,
                                Title = "Out of Station Cancelled",
                                Message = altMsg,
                                Type = "OUT_OF_STATION",
                                IsRead = false,
                                CreatedAt = _context.Clock.LocalTime.DateTime
                            };
                            _context.Notifications.Add(model);
                            await _context.SaveChangesAsync();
                        }
                    }

                    if (role == "RESIDENT")
                    {
                        var provUserIds = subId.HasValue
                            ? (await (from s in _context.Subscriptions
                            join sp in _context.ServiceProviders on s.ProviderId equals sp.ProviderId
                            where s.SubscriptionId == subId.Value
                            select sp.UserId)
                                .ToListAsync()).ToList()
                            : (await (from s in _context.Subscriptions
                            join sp in _context.ServiceProviders on s.ProviderId equals sp.ProviderId
                            where s.ResidentId == userId && s.Status.ToUpper() == "ACTIVE"
                            select sp.UserId)
                                .ToListAsync()).ToList();

                        foreach (int provUid in provUserIds)
                        {
                            if (provUid > 0 && notifiedUserIds.Add(provUid))
                            {
                                string resumeMsg = $"{requesterName} has resumed regular services.";
                                {
                                    var model = new Notification
                                    {
                                        UserId = provUid,
                                        Title = "Services Resumed",
                                        Message = resumeMsg,
                                        Type = "VISIT",
                                        IsRead = false,
                                        CreatedAt = _context.Clock.LocalTime.DateTime
                                    };
                                    _context.Notifications.Add(model);
                                    await _context.SaveChangesAsync();
                                }
                            }
                        }
                    }
                    else if (role == "PROVIDER")
                    {
                        var resUserIds = subId.HasValue
                            ? (await _context.Subscriptions
                                .Where(row => row.SubscriptionId == subId.Value)
                                .Select(row => row.ResidentId)
                                .ToListAsync()).ToList()
                            : (await (from s in _context.Subscriptions
                            join sp in _context.ServiceProviders on s.ProviderId equals sp.ProviderId
                            where sp.UserId == userId && s.Status.ToUpper() == "ACTIVE"
                            select s.ResidentId)
                                .ToListAsync()).ToList();

                        foreach (int resUid in resUserIds)
                        {
                            if (resUid > 0 && notifiedUserIds.Add(resUid))
                            {
                                string resumeMsg = $"{requesterName} is back and has resumed regular deliveries.";
                                {
                                    var model = new Notification
                                    {
                                        UserId = resUid,
                                        Title = "Provider Resumed Services",
                                        Message = resumeMsg,
                                        Type = "VISIT",
                                        IsRead = false,
                                        CreatedAt = _context.Clock.LocalTime.DateTime
                                    };
                                    _context.Notifications.Add(model);
                                    await _context.SaveChangesAsync();
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            return affected;
        }

        private async Task<IEnumerable<dynamic>> GetDelegationsOutOfStationRequest(int userId)
        {
            await ExpireOldOutOfStation();
            var statuses = new[] { "PENDING", "ACTIVE", "DECLINED", "CANCELLED" };
            var delegations =
                from period in _context.OutOfStationPeriods
                join sender in _context.Users on period.UserId equals sender.UserId
                join recipient in _context.Users on period.AlternateUserId equals (int?)recipient.UserId
                from subscription in _context.Subscriptions.Where(s => s.SubscriptionId == period.SubscriptionId).DefaultIfEmpty()
                from service in _context.Services.Where(s => s.ServiceId == subscription.ServiceId).DefaultIfEmpty()
                where period.Action == "ALTERNATE" && statuses.Contains(period.Status)
                    && (period.UserId == userId || period.AlternateUserId == userId)
                orderby period.CreatedAt descending, period.OosId descending
                select new
                {
                    period.OosId,
                    DecisionId = period.OosId,
                    SenderId = period.UserId,
                    SenderRole = period.UserRole,
                    SenderName = sender.UserName,
                    RecipientId = period.AlternateUserId,
                    RecipientName = recipient.UserName,
                    ServiceDate = period.StartDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    period.CreatedAt, period.SubscriptionId, ServiceName = service.Service, subscription.ProductDetails,
                    VisitFrom = subscription.VisitTime,
                    VisitTo = subscription.VisitEndTime,
                    Status = period.Status == "ACTIVE" ? "ACCEPTED" : period.Status == "DECLINED" ? "REJECTED" : period.Status
                };

            return await delegations.ToListAsync();
        }
    }
}
