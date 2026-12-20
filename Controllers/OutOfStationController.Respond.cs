// =====================================================
// FILE: OutOfStationController.Respond.cs
// PURPOSE: Coverage recipient ka accept action le kar delegation status refresh karo. Coverage recipient ka decline action le kar delegation ka updated result dikhao.
// SCREEN / FEATURE: Out of Station coverage accept, Out of Station coverage decline
// PARENT / CALLER: OutOfStationController.cs, Program.cs dependency injection
// RELATED FRONTEND: CoverageRequestCard.jsx, useCommunityData.js, communityService.js
// BACKEND CONTROLLER: OutOfStationController.cs
// BACKEND DATA ACCESS: OutOfStationController.Respond.cs
// DATABASE TABLES: OutOfStation, Alternate, User, Address, Subscription, Service, Notification, ServiceProvider
// API ENDPOINTS: POST /api/outofstation/respond
// FUNCTIONALITIES: Respond
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Alternate ka coverage jawab record karta hai.

// 🎓 BEGINNER GUIDE — OUT OF STATION REPOSITORY (ACCEPT / DECLINE COVERAGE)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class OutOfStationController
    {
        // 📱 USED IN SCREEN: Notifications -> Accept / Decline Out of Station Coverage Request
        // PURPOSE: Coverage recipient ka accept action le kar delegation status refresh karo.
        // DATA SOURCE: Caller arguments (int oosId, int alternateUserId, string action) deta hai. SQL data OutOfStation, Alternate, User, Address, Subscription, Service, Notification, ServiceProvider se aata ya us mein jata hai.
        // WORKING: oosId, alternateUserId aur action se eligible coverage decision resolve hota hai. Related records aur notification changes response ke sath return hote hain.
        // RELATED FILES: OutOfStationController.cs → Respond, CoverageRequestCard.jsx → CoverageRequestCard, useCommunityData.js → respondToCoverage, communityService.js → updateCoverageRequest.
        private async Task<dynamic> RespondOutOfStationRequest(int oosId, int alternateUserId, string action)
        {
            await ExpireOldOutOfStation();

            // PURPOSE: OOS COVERAGE LOOKUP ka backend qadam trace karna.
            // DATA SOURCE: oosId se incoming coverage kis plan ki hai, is ki lookup hoti hai.
            // WORKING: OutOfStation row ka current status aur alternate ki identity aglay validation aur accept/decline branch ko milti hai.
            // RELATED FILES: OutOfStationController.Respond.cs → Respond. Complete caller flow ke liye OOS_REQUEST_ACCEPT search karo.
            var oos = (dynamic?)await _context.OutOfStationPeriods
                .Where(row => row.OosId == oosId)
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
                .FirstOrDefaultAsync();

            if (oos == null)
            {
                return new { success = false, message = "Out of station request not found." };
            }

            if (((string)oos.status).ToUpperInvariant() != "PENDING")
            {
                return new { success = false, message = $"Request is already {oos.status}." };
            }

            if (oos.alternate_user_id != null && (int)oos.alternate_user_id != alternateUserId)
            {
                return new { success = false, message = "You are not authorized to respond to this delegation." };
            }

            int requesterUserId = (int)oos.user_id;
            int? altId = oos.alternate_id != null ? (int?)oos.alternate_id : null;
            int? subId = oos.subscription_id != null ? (int?)oos.subscription_id : null;

            if (oos.alternate_user_id == null)
            {
                if (altId.HasValue)
                {
                    var altRec = (dynamic?)await _context.Alternates
                        .Where(row => row.AlternateId == altId)
                        .Select(row => new { name = row.Name, phone = row.Phone })
                        .FirstOrDefaultAsync();
                    if (altRec != null)
                    {
                        string name = (string)(altRec.name ?? "");
                        string phone = (string)(altRec.phone ?? "");
                        var matchUser = (dynamic?)await _context.Users
                            .Where(row => row.UserId == alternateUserId && (row.UserName == name || row.ContactNo == phone))
                            .Select(row => new { user_id = row.UserId })
                            .FirstOrDefaultAsync();
                        if (matchUser == null)
                        {
                            return new { success = false, message = "You are not authorized to respond to this delegation." };
                        }
                    }
                    else
                    {
                        return new { success = false, message = "Alternate record not found." };
                    }
                }
                else
                {
                    return new { success = false, message = "No alternate user or record associated with this request." };
                }
            }

            string requesterName = await _context.Users
                .Where(row => row.UserId == requesterUserId)
                .Select(row => row.UserName)
                .FirstOrDefaultAsync() ?? "Resident";

            string alternateName = await _context.Users
                .Where(row => row.UserId == alternateUserId)
                .Select(row => row.UserName)
                .FirstOrDefaultAsync() ?? "Neighbour";

            string alternateAddress = await _context.Addresses
                .Where(row => row.UserId == alternateUserId)
                .OrderByDescending(row => row.AddressId)
                .Select(row => row.Area)
                .FirstOrDefaultAsync() ?? "";

            if (string.IsNullOrWhiteSpace(alternateAddress) && altId.HasValue)
            {
                alternateAddress = await _context.Alternates
                    .Where(row => row.AlternateId == altId.Value)
                    .Select(row => row.Address)
                    .FirstOrDefaultAsync() ?? "neighbour house";
            }

            if (string.IsNullOrWhiteSpace(alternateAddress))
            {
                alternateAddress = "neighbour house";
            }

            string subServiceName = "service";
            int? scopedResidentId = null;
            int? scopedProviderId = null;
            if (subId.HasValue)
            {
                var subInfo = (dynamic?)await (from s in _context.Subscriptions
                from srv in _context.Services.Where(srv => s.ServiceId == srv.ServiceId).DefaultIfEmpty()
                where s.SubscriptionId == subId.Value
                select new { resident_id = s.ResidentId, provider_id = s.ProviderId, ServiceName = srv.Service })
                    .FirstOrDefaultAsync();
                if (subInfo != null)
                {
                    scopedResidentId = (int)subInfo.resident_id;
                    scopedProviderId = (int)subInfo.provider_id;
                    subServiceName = (string)(subInfo.ServiceName ?? "service");
                }
            }

            string oosRole = (string)(oos.user_role ?? "RESIDENT");

            if (action.ToUpperInvariant() == "ACCEPT")
            {
                await _context.OutOfStationPeriods
                    .Where(row => row.OosId == oosId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Status, "ACTIVE")
                        .SetProperty(row => row.AlternateUserId, alternateUserId));

                if (oosRole.ToUpperInvariant() == "PROVIDER")
                {
                    string provMsg = subId.HasValue
                        ? $"{alternateName} accepted your request to cover {subServiceName}."
                        : $"{alternateName} accepted your request to cover your service deliveries.";
                    {
                        var model = new Notification
                        {
                            UserId = requesterUserId,
                            Title = "Coverage Request Accepted! 🤝",
                            Message = provMsg,
                            Type = "OUT_OF_STATION",
                            IsRead = false,
                            CreatedAt = _context.Clock.LocalTime.DateTime
                        };
                        _context.Notifications.Add(model);
                        await _context.SaveChangesAsync();
                    }

                    var residentIds = new List<int>();
                    if (scopedResidentId.HasValue)
                    {
                        residentIds.Add(scopedResidentId.Value);
                    }
                    else
                    {

residentIds = await (
                                from subscription in _context.Subscriptions
                                join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                                where provider.UserId == requesterUserId&& subscription.Status.ToUpper() == "ACTIVE"
                                select subscription.ResidentId).ToListAsync();
                    }

                    foreach (int resId in residentIds.Distinct())
                    {
                        string serviceText = subServiceName.EndsWith("delivery", StringComparison.OrdinalIgnoreCase)
                            ? subServiceName
                            : $"{subServiceName} delivery";
                        string resMsg = $"{requesterName} is on leave. Your {serviceText} will be covered by {alternateName}.";
                        {
                            var model = new Notification
                            {
                                UserId = resId,
                                Title = "Provider Out of Station Notice",
                                Message = resMsg,
                                Type = "ALTERNATE",
                                IsRead = false,
                                CreatedAt = _context.Clock.LocalTime.DateTime
                            };
                            _context.Notifications.Add(model);
                            await _context.SaveChangesAsync();
                        }
                    }

                    return new { success = true, message = "Coverage request accepted. Alternate provider is now active." };
                }
                else
                {
                    string resMsg = subId.HasValue
                        ? $"{alternateName} accepted your request to receive your {subServiceName} while you are away."
                        : $"{alternateName} accepted your request to receive your deliveries while you are away.";
                    {
                        var model = new Notification
                        {
                            UserId = requesterUserId,
                            Title = "Out of Station Request Accepted! 🤝",
                            Message = resMsg,
                            Type = "OUT_OF_STATION",
                            IsRead = false,
                            CreatedAt = _context.Clock.LocalTime.DateTime
                        };
                        _context.Notifications.Add(model);
                        await _context.SaveChangesAsync();
                    }

                    var subProviderIds = new List<int>();
                    if (scopedProviderId.HasValue)
                    {
                        subProviderIds.Add(scopedProviderId.Value);
                    }
                    else
                    {
                        subProviderIds = (await _context.Subscriptions
                            .Where(row => row.ResidentId == requesterUserId && row.Status.ToUpper() == "ACTIVE")
                            .Select(row => row.ProviderId)
                            .ToListAsync()).ToList();
                    }

                    foreach (int provId in subProviderIds.Distinct())
                    {
                        int provUserId = await _context.ServiceProviders
                            .Where(row => row.ProviderId == provId)
                            .Select(row => row.UserId)
                            .FirstOrDefaultAsync();

                        if (provUserId > 0)
                        {
                            string provMsg = $"{requesterName} is out of station. Deliver {subServiceName} to {alternateName} at {alternateAddress}.";
                            {
                                var model = new Notification
                                {
                                    UserId = provUserId,
                                    Title = "Resident Out of Station Notice",
                                    Message = provMsg,
                                    Type = "ALTERNATE",
                                    IsRead = false,
                                    CreatedAt = _context.Clock.LocalTime.DateTime
                                };
                                _context.Notifications.Add(model);
                                await _context.SaveChangesAsync();
                            }
                        }
                    }

                    return new { success = true, message = "Out of station request accepted. Alternate is now active." };
                }
            }
            else
            {
                await _context.OutOfStationPeriods
                    .Where(row => row.OosId == oosId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Status, "DECLINED"));

                if (oosRole.ToUpperInvariant() == "PROVIDER")
                {
                    string provMsg = $"{alternateName} declined your request to cover {subServiceName}.";
                    {
                        var model = new Notification
                        {
                            UserId = requesterUserId,
                            Title = "Coverage Request Declined ⚠️",
                            Message = provMsg,
                            Type = "OUT_OF_STATION",
                            IsRead = false,
                            CreatedAt = _context.Clock.LocalTime.DateTime
                        };
                        _context.Notifications.Add(model);
                        await _context.SaveChangesAsync();
                    }

                    return new { success = true, message = "Coverage request declined. Provider notified." };
                }
                else
                {
                    string resMsg = $"{alternateName} declined your request to receive {subServiceName}.";
                    {
                        var model = new Notification
                        {
                            UserId = requesterUserId,
                            Title = "Out of Station Request Declined ⚠️",
                            Message = resMsg,
                            Type = "OUT_OF_STATION",
                            IsRead = false,
                            CreatedAt = _context.Clock.LocalTime.DateTime
                        };
                        _context.Notifications.Add(model);
                        await _context.SaveChangesAsync();
                    }

                    return new { success = true, message = "Out of station request declined. Resident notified." };
                }
            }
        }

    }
}
