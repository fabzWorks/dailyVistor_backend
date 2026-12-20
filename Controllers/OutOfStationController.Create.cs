// =====================================================
// FILE: OutOfStationController.Create.cs
// PURPOSE: Plan ko OutOfStation mein per subscription save karo aur alternate ho to coverage ka record taiyar karo. Coverage request aur status updates ka data notification list tak pohanchao. Purani ya already applied dates aur empty selection ke liye action ko roko jahan code mein checks lage hain.
// SCREEN / FEATURE: Out of Station database save, Out of Station coverage notification, Out of Station date validation, Out of Station save request
// PARENT / CALLER: OutOfStationController.cs, Program.cs dependency injection
// RELATED FRONTEND: outOfStationApi.js, useCommunityData.js, communityService.js, CoverageRequestCard.jsx, OutOfStationCalendar.jsx, OutOfStationScreen.jsx, OutOfStationCalendar.jsx, VisitorSchedule.jsx
// BACKEND CONTROLLER: OutOfStationController.cs
// BACKEND DATA ACCESS: OutOfStationController.Create.cs, OutOfStationController.cs
// DATABASE TABLES: Subscription, ServiceProvider, Service, User, Alternate, OutOfStation, Notification
// API ENDPOINTS: POST /api/outofstation, GET /api/outofstation/delegations/{userId:int}, GET /api/outofstation/delegations/{id}
// FUNCTIONALITIES: Create
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Time-away plan ke pause aur redirect decisions save karta hai.

// 🎓 BEGINNER GUIDE — OUT OF STATION REPOSITORY (CREATE LEAVE / REDIRECT)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class OutOfStationController
    {
        // PURPOSE: Plan ko OutOfStation mein per subscription save karo aur alternate ho to coverage ka record taiyar karo.
        // DATA SOURCE: Caller arguments (             int userId,             string userRole,             DateTime startDate,             DateTime endDate,             string action,             int? alternateId,             int? subscriptionId = null) deta hai. SQL data Subscription, ServiceProvider, Service, User, Alternate, OutOfStation, Notification se aata ya us mein jata hai.
        // WORKING: Plan ki role, subscription, dates aur linked alternate validate hoti hain. OutOfStation row pehle save hoti hai. Coverage aur affected users ki notifications ke liye alag INSERT calls chalti hain.
        // RELATED FILES: OutOfStationController.cs → Create, outOfStationApi.js → saveResidentOos, useCommunityData.js → saveOutOfStation, communityService.js → createOutOfStation, OutOfStationController.cs → GetDelegations, OutOfStationController.cs → GetDelegations.
        private async Task<int> InsertOutOfStationRequest(
            int userId,
            string userRole,
            DateTime startDate,
            DateTime endDate,
            string action,
            int? alternateId,
            int? subscriptionId = null)
        {
            await ExpireOldOutOfStation();

            string normalizedRole = (userRole ?? "RESIDENT").Trim().ToUpperInvariant();
            string normalizedAction = (action ?? "PAUSE").Trim().ToUpperInvariant();

            if (startDate.Date > endDate.Date)
            {
                throw new InvalidOperationException("End date must be on or after start date.");
            }

            if (normalizedAction != "PAUSE" && normalizedAction != "ALTERNATE")
            {
                throw new InvalidOperationException("Invalid Out of Station action. Use PAUSE or ALTERNATE.");
            }

            // --------------------------------------------------------------------
            // STEP 0: VALIDATE SUBSCRIPTION OWNERSHIP (WHEN subscriptionId IS GIVEN)
            // --------------------------------------------------------------------
            int? subResidentId = null;
            int? subProviderId = null;
            int? subServiceId = null;
            string subServiceName = "service";
            string subResidentName = "Resident";

            if (subscriptionId.HasValue && subscriptionId.Value > 0)
            {
                var sub = (dynamic?)await (from s in _context.Subscriptions
                join sp in _context.ServiceProviders on s.ProviderId equals sp.ProviderId
                from srv in _context.Services.Where(srv => s.ServiceId == srv.ServiceId).DefaultIfEmpty()
                from ru in _context.Users.Where(ru => s.ResidentId == ru.UserId).DefaultIfEmpty()
                where s.SubscriptionId == subscriptionId.Value
                select new
                    {
                        subscription_id = s.SubscriptionId,
                        resident_id = s.ResidentId,
                        provider_id = s.ProviderId,
                        service_id = s.ServiceId,
                        status = s.Status,
                        ProviderUserId = sp.UserId,
                        ServiceName = srv.Service,
                        ResidentName = ru.UserName
                    })
                    .FirstOrDefaultAsync();

                if (sub == null)
                {
                    throw new InvalidOperationException("Selected subscription was not found.");
                }

                string subStatus = ((string)(sub.status ?? "")).ToUpperInvariant();
                if (subStatus != "ACTIVE")
                {
                    throw new InvalidOperationException("Out of Station can only be configured for active subscriptions.");
                }

                subResidentId = (int)sub.resident_id;
                subProviderId = (int)sub.provider_id;
                subServiceId = (int)sub.service_id;
                subServiceName = (string)(sub.ServiceName ?? "service");
                subResidentName = (string)(sub.ResidentName ?? "Resident");

                if (normalizedRole == "RESIDENT" && subResidentId != userId)
                {
                    throw new InvalidOperationException("You can only configure Out of Station for your own active subscriptions.");
                }
                if (normalizedRole == "PROVIDER" && (int)sub.ProviderUserId != userId)
                {
                    throw new InvalidOperationException("You can only transfer or pause subscriptions assigned to you.");
                }
            }

            // --------------------------------------------------------------------
            // STEP 1: RESOLVE & VALIDATE CONNECTED ALTERNATE (IF action == ALTERNATE)
            // --------------------------------------------------------------------
            int? alternateUserId = null;
            int? validatedAltId = null;

            if (normalizedAction == "ALTERNATE")
            {
                if (!alternateId.HasValue || alternateId.Value <= 0)
                {
                    throw new InvalidOperationException(normalizedRole == "PROVIDER"
                        ? "Please select a connected alternate service provider."
                        : "Please select a connected neighbour from your alternates.");
                }

                // Strictly verify the alternate belongs to this user and is ACTIVE
                // PURPOSE: OOS LINKED ALTERNATE LOOKUP ka backend qadam trace karna.
                // DATA SOURCE: Frontend-selected alternateId aur plan owner ka userId.
                // WORKING: Alternate row se linked account ki detail verify hoti hai. Is identity se coverage recipient resolve hota hai.
                // RELATED FILES: OutOfStationController.Create.cs → Create. Complete caller flow ke liye OOS_NEIGHBOUR_SELECTION search karo.
                var altRecord = (dynamic?)await _context.Alternates
                    .Where(row => row.AlternateId == alternateId.Value && row.UserId == userId && row.Status.ToUpper() == "ACTIVE")
                    .Select(row => new
                    {
                        alternate_id = row.AlternateId,
                        user_id = row.UserId,
                        user_role = row.UserRole,
                        name = row.Name,
                        phone = row.Phone,
                        location_note = row.LocationNote,
                        status = row.Status,
                        linked_user_id = row.LinkedUserId
                    })
                    .FirstOrDefaultAsync();

                if (altRecord == null)
                {
                    throw new InvalidOperationException(normalizedRole == "PROVIDER"
                        ? "Selected alternate provider was not found in your connected alternates."
                        : "Selected neighbour was not found in your connected resident alternates.");
                }

                validatedAltId = (int)altRecord.alternate_id;
                string altName = ((string)(altRecord.name ?? "")).Trim();
                string altPhone = ((string)(altRecord.phone ?? "")).Trim();
                string expectedUserRole = normalizedRole == "PROVIDER" ? "PROVIDER" : "RESIDENT";

                // Match registered user by role first, then fallback to name/phone
                int? linkedUserId = (int?)altRecord.linked_user_id;
                var userRow = (dynamic?)await _context.Users
                    .Where(row => row.Role.ToUpper() == expectedUserRole && (row.UserId == linkedUserId || (linkedUserId == null && ((row.UserName.ToLower().Trim() == altName.ToLower().Trim() && altName != "") || (row.ContactNo!.Trim() == altPhone.Trim() && altPhone != "")))))
                    .OrderByDescending(row => (row.UserName.ToLower().Trim() == altName.ToLower().Trim()))
                    .ThenBy(row => row.UserId)
                    .Select(row => new { user_id = row.UserId, role = row.Role })
                    .FirstOrDefaultAsync();

                if (userRow == null && !linkedUserId.HasValue)
                {
                    userRow = (dynamic?)await _context.Users
                        .Where(row => (row.UserName.ToLower().Trim() == altName.ToLower().Trim() && altName != "") || (row.ContactNo!.Trim() == altPhone.Trim() && altPhone != ""))
                        .Select(row => new { user_id = row.UserId, role = row.Role })
                        .FirstOrDefaultAsync();
                }

                if (userRow != null)
                {
                    alternateUserId = (int)userRow.user_id;
                }

                if (alternateUserId.HasValue && alternateUserId.Value == userId)
                {
                    throw new InvalidOperationException("You cannot assign yourself as your own alternate.");
                }

                if (!alternateUserId.HasValue)
                {
                    throw new InvalidOperationException("Could not find a registered account for the selected alternate.");
                }

                // STRICT SAME-SERVICE VALIDATION FOR PROVIDER TRANSFERS
                if (normalizedRole == "PROVIDER")
                {
                    int? requesterServiceId = subServiceId ?? await _context.ServiceProviders
                        .Where(row => row.UserId == userId)
                        .Select(row => (int?)row.ServiceId)
                        .FirstOrDefaultAsync();

                    var altProviders = ((IEnumerable<dynamic>)await (from sp in _context.ServiceProviders
                    join srv in _context.Services on sp.ServiceId equals srv.ServiceId
                    where sp.UserId == alternateUserId.Value
                    select new { service_id = sp.ServiceId, ServiceName = srv.Service })
                        .ToListAsync()).ToList();

                    if (!altProviders.Any())
                    {
                        throw new InvalidOperationException("Selected alternate is not registered as a service provider.");
                    }

                    if (requesterServiceId.HasValue && !altProviders.Any(p => (int)p.service_id == requesterServiceId.Value))
                    {
                        string reqServiceName = await _context.Services
                            .Where(row => row.ServiceId == requesterServiceId.Value)
                            .Select(row => row.Service)
                            .FirstOrDefaultAsync() ?? subServiceName;
                        throw new InvalidOperationException($"Selected alternate provider must offer {reqServiceName}.");
                    }
                }
            }

            // --------------------------------------------------------------------
            // STEP 2: PER-SUBSCRIPTION OVERLAP CHECK
            // --------------------------------------------------------------------
            // PURPOSE: OOS ACTIVE PLAN LOOKUP ka backend qadam trace karna.
            // DATA SOURCE: Create ke userId, subscription/date range aur action filters.
            // WORKING: Query existing time-away plan check karti hai. Agla branch reused plan ya save path decide karta hai.
            // RELATED FILES: OutOfStationController.Create.cs → Create. Complete caller flow ke liye OOS_DATABASE_SAVE search karo.
            var existingOos = (dynamic?)await _context.OutOfStationPeriods
                .Where(row => row.UserId == userId && row.UserRole.ToUpper() == normalizedRole && new[] { "ACTIVE", "PENDING" }.Contains(row.Status) && ((subscriptionId == null) || (row.SubscriptionId == subscriptionId) || (row.SubscriptionId == null)) && (((startDate.Date >= row.StartDate && startDate.Date <= row.EndDate)) || ((endDate.Date >= row.StartDate && endDate.Date <= row.EndDate)) || ((row.StartDate >= startDate.Date && row.StartDate <= endDate.Date))))
                .Select(row => new
                {
                    oos_id = row.OosId,
                    action = row.Action,
                    alternate_id = row.AlternateId,
                    alternate_user_id = row.AlternateUserId,
                    start_date = row.StartDate,
                    end_date = row.EndDate,
                    subscription_id = row.SubscriptionId
                })
                .FirstOrDefaultAsync();

            if (existingOos != null)
            {
                string exAction = (string)(existingOos.action ?? "");
                int? exAltUserId = (int?)existingOos.alternate_user_id;
                int? exSubId = (int?)existingOos.subscription_id;
                DateTime exStart = Convert.ToDateTime(existingOos.start_date).Date;
                DateTime exEnd = Convert.ToDateTime(existingOos.end_date).Date;

                if (string.Equals(exAction, normalizedAction, StringComparison.OrdinalIgnoreCase) &&
                    exAltUserId == alternateUserId &&
                    exSubId == subscriptionId &&
                    exStart == startDate.Date &&
                    exEnd == endDate.Date)
                {
                    return (int)existingOos.oos_id; // Idempotent retry
                }

                throw new InvalidOperationException(
                    $"An out-of-station period ({exStart:yyyy-MM-dd} to {exEnd:yyyy-MM-dd}, {exAction}) already overlaps with these dates for this subscription."
                );
            }

            string initialStatus = (normalizedAction == "ALTERNATE" && alternateUserId.HasValue) ? "PENDING" : "ACTIVE";

            // --------------------------------------------------------------------
            // STEP 3: INSERT ROW INTO OUTOFSTATION TABLE
            // --------------------------------------------------------------------
            // PURPOSE: OOS PLAN INSERT ka backend qadam trace karna.
            // DATA SOURCE: Validated dates, user role, subscription aur optional alternate ki resolved values.
            // WORKING: INSERT per-plan decision aur status save karta hai. Inserted oosId notifications aur response ke liye use hota hai.
            // RELATED FILES: OutOfStationController.Create.cs → Create. Complete caller flow ke liye OOS_DATABASE_SAVE search karo.
            var period = new OutOfStation
            {
                UserId = userId, UserRole = normalizedRole, SubscriptionId = subscriptionId,
                StartDate = startDate.Date, EndDate = endDate.Date, Action = normalizedAction,
                AlternateId = validatedAltId, AlternateUserId = alternateUserId, Status = initialStatus
            };
            _context.OutOfStationPeriods.Add(period);
            await _context.SaveChangesAsync();
            int oosId = period.OosId;

            // --------------------------------------------------------------------
            // STEP 4: SEND TARGETED NOTIFICATIONS (PER SUBSCRIPTION)
            // --------------------------------------------------------------------
            try
            {
                string requesterName = await _context.Users
                    .Where(row => row.UserId == userId)
                    .Select(row => row.UserName)
                    .FirstOrDefaultAsync() ?? (normalizedRole == "PROVIDER" ? "Provider" : "Resident");

                string dateRangeText = startDate.Date == endDate.Date
                    ? $"{startDate:MMM dd}"
                    : $"{startDate:MMM dd} to {endDate:MMM dd}";

                if (normalizedRole == "RESIDENT")
                {
                    if (normalizedAction == "ALTERNATE" && alternateUserId.HasValue)
                    {
                        string serviceLabel = subscriptionId.HasValue
                            ? (subServiceName.EndsWith("delivery", StringComparison.OrdinalIgnoreCase)
                                ? $"their {subServiceName}"
                                : $"their {subServiceName} delivery")
                            : "their deliveries";
                        string msg = $"{requesterName} requested you to receive {serviceLabel} on {dateRangeText} (OOS_ID: {oosId}).";
                        {
                            var model = new Notification
                            {
                                UserId = alternateUserId.Value,
                                Title = "Out of Station Delivery Request 🏖️",
                                Message = msg,
                                Type = "OUT_OF_STATION",
                                IsRead = false,
                                CreatedAt = _context.Clock.LocalTime.DateTime
                            };
                            _context.Notifications.Add(model);
                            await _context.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        // PAUSE: Notify only the affected subscription's provider (or all active providers if legacy null subscriptionId)
                        var providerIds = new List<int>();
                        if (subProviderId.HasValue)
                        {
                            providerIds.Add(subProviderId.Value);
                        }
                        else
                        {
                            providerIds = (await _context.Subscriptions
                                .Where(row => row.ResidentId == userId && row.Status.ToUpper() == "ACTIVE")
                                .Select(row => row.ProviderId)
                                .ToListAsync()).ToList();
                        }

                        foreach (int provId in providerIds.Distinct())
                        {
                            int provUserId = await _context.ServiceProviders
                                .Where(row => row.ProviderId == provId)
                                .Select(row => row.UserId)
                                .FirstOrDefaultAsync();

                            if (provUserId > 0)
                            {
                                string pauseMsg = subscriptionId.HasValue
                                    ? $"{requesterName} paused {subServiceName} (Out of Station) for {dateRangeText}."
                                    : $"{requesterName} is out of station (PAUSED). Services paused until {endDate:MMM dd}.";
                                {
                                    var model = new Notification
                                    {
                                        UserId = provUserId,
                                        Title = "Resident Out of Station Notice",
                                        Message = pauseMsg,
                                        Type = "ALTERNATE",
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
                else if (normalizedRole == "PROVIDER")
                {
                    if (normalizedAction == "ALTERNATE" && alternateUserId.HasValue)
                    {
                        string scopeText = subscriptionId.HasValue
                            ? $"{subServiceName} for {subResidentName}"
                            : "their service deliveries";
                        string msg = $"{requesterName} requested you to cover {scopeText} on {dateRangeText} (OOS_ID: {oosId}).";
                        {
                            var model = new Notification
                            {
                                UserId = alternateUserId.Value,
                                Title = "Out of Station Coverage Request 🛠️",
                                Message = msg,
                                Type = "OUT_OF_STATION",
                                IsRead = false,
                                CreatedAt = _context.Clock.LocalTime.DateTime
                            };
                            _context.Notifications.Add(model);
                            await _context.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        // PAUSE: Notify only the affected subscription's resident (or all active residents if legacy null subscriptionId)
                        var residentIds = new List<int>();
                        if (subResidentId.HasValue)
                        {
                            residentIds.Add(subResidentId.Value);
                        }
                        else
                        {

residentIds = await (
                                from subscription in _context.Subscriptions
                                join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                                where provider.UserId == userId&& subscription.Status.ToUpper() == "ACTIVE"
                                select subscription.ResidentId).ToListAsync();
                        }

                        foreach (int resId in residentIds.Distinct())
                        {
                            string leaveMsg = subscriptionId.HasValue
                                ? $"{requesterName} paused {subServiceName} (Out of Station) for {dateRangeText}."
                                : $"{requesterName} is on leave. Services temporarily paused until {endDate:MMM dd}.";
                            {
                                var model = new Notification
                                {
                                    UserId = resId,
                                    Title = "Provider Out of Station Notice",
                                    Message = leaveMsg,
                                    Type = "ALTERNATE",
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
            catch { }

            return oosId;
        }

    }
}
