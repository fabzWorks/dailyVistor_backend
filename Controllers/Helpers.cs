using fyp2.Data;
using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers
{
    // Chhote kaam jo kai controllers mein chahiye hote hain, ek hi jagah (baar baar likhna nahi padta).
    public static class Helpers
    {
        public static IQueryable<SubscriptionEntity> VisibleSubscriptions(AppDbContext db) =>
            db.Subscriptions.Where(s => s.Status != "COMPLETED" || s.CancellationRequestedAt == null);

        public static List<UserEntity> LockAlternatePair(AppDbContext db, int firstUserId, int secondUserId) =>
            db.Users.FromSqlInterpolated($@"
                SELECT * FROM `User` WHERE user_id IN ({firstUserId}, {secondUserId})
                ORDER BY user_id FOR UPDATE").AsNoTracking().ToList();

        public static IQueryable<AlternateInvitationEntity> AlternateInvitationsForPair(AppDbContext db, int firstUserId, int secondUserId) =>
            db.AlternateInvitations.Where(i =>
                (i.RequesterId == firstUserId && i.InviteeId == secondUserId) ||
                (i.RequesterId == secondUserId && i.InviteeId == firstUserId));

        public static IQueryable<AlternateEntity> LinkedAlternatesForPair(AppDbContext db, int firstUserId, int secondUserId) =>
            db.Alternates.Where(a =>
                (a.UserId == firstUserId && a.LinkedUserId == secondUserId) ||
                (a.UserId == secondUserId && a.LinkedUserId == firstUserId));

        public static IQueryable<AlternateInvitationEntity> CurrentAlternateInvitations(AppDbContext db) =>
            db.AlternateInvitations.Where(i => i.Status != "ACCEPTED" ||
                (db.Alternates.Any(a => a.UserId == i.RequesterId && a.LinkedUserId == i.InviteeId) &&
                 db.Alternates.Any(a => a.UserId == i.InviteeId && a.LinkedUserId == i.RequesterId)));

        // ---- Do jagahon ke beech doori (km), "Haversine" formula. Pehle ye SQL mein hota tha. ----
        public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            double dLat = ToRadians(lat2 - lat1);
            double dLon = ToRadians(lon2 - lon1);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            return 6371 * 2 * Math.Asin(Math.Sqrt(a));
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }

        // ---- User ka sab se naya address (user ki "maujooda location") ----
        public static AddressEntity? LatestAddress(AppDbContext db, int userId)
        {
            return db.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AddressId)
                .FirstOrDefault();
        }

        // ---- Kai users ka sab se naya address ek saath: { userId -> address } ----
        public static Dictionary<int, AddressEntity> LatestAddresses(AppDbContext db, List<int> userIds)
        {
            var all = db.Addresses
                .Where(a => userIds.Contains(a.UserId))
                .ToList();

            return all
                .GroupBy(a => a.UserId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.AddressId).First());
        }

        // ---- "House 12, F-7, Islamabad" (khali hisse chhor deta hai) ----
        public static string JoinAddress(AddressEntity? a)
        {
            if (a == null)
            {
                return "";
            }

            var parts = new[] { a.AddressLine, a.Area, a.City }.Where(p => p != null);
            return string.Join(", ", parts);
        }

        // ---- Notification banao. Save karna caller ka kaam hai (db.SaveChanges()). ----
        public static void AddNotification(AppDbContext db, int userId, string title, string message, string type)
        {
            db.Notifications.Add(new NotificationEntity
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                IsRead = false
            });
        }

        // ---- Provider ki prices: { "cowmilk" -> 100, ... } (naam normalize hota hai) ----
        public static Dictionary<string, decimal> PriceMap(AppDbContext db, int providerId)
        {
            var rows = (from pp in db.ProviderPrices
                        join p in db.Products on pp.ProductId equals p.ProductId
                        where pp.ProviderId == providerId
                        select new { p.ProductName, pp.Price }).ToList();

            var map = new Dictionary<string, decimal>();
            foreach (var r in rows)
            {
                map[ScheduleLogic.NormalizeProduct(r.ProductName)] = r.Price;
            }
            return map;
        }

        // ---- Provider ki shifts (din + time) ----
        public static List<ShiftWindow> ShiftWindows(AppDbContext db, int providerId)
        {
            var shifts = db.Shifts
                .Where(s => s.ProviderId == providerId)
                .Select(s => new
                {
                    s.Days,
                    s.StartTime,
                    s.EndTime
                })
                .ToList();

            return shifts.Select(s => new ShiftWindow
            {
                Days = ScheduleLogic.ExpandDays(s.Days),
                Start = s.StartTime,
                End = s.EndTime
            }).ToList();
        }

        // ---- Is provider (userId) ke qareeb doosre providers jo "alternate" ban sakte hain ----
        // Same-service providers come first, followed by distance.
        public static List<NearbyProvider> NearbyProvidersForAlternate(AppDbContext db, int userId,
            double? searchRadiusKm = null, int? candidateUserId = null)
        {
            var result = new List<NearbyProvider>();

            var me = db.ServiceProviders
                .Where(sp => sp.UserId == userId)
                .Select(sp => new
                {
                    sp.ServiceId,
                    sp.ServiceRadiusKm
                })
                .FirstOrDefault();
            var myAddress = LatestAddress(db, userId);

            if (me == null || myAddress == null || (myAddress.Latitude == 0 && myAddress.Longitude == 0))
            {
                return result;
            }

            // Doosre saare providers (naam aur service ke saath)
            var others = (from sp in db.ServiceProviders
                          join u in db.Users on sp.UserId equals u.UserId
                          join s in db.Services on sp.ServiceId equals s.ServiceId
                          where sp.UserId != userId && u.Role == "PROVIDER" &&
                                (candidateUserId == null || sp.UserId == candidateUserId)
                          select new
                          {
                              sp.ServiceId,
                              u.UserId,
                              u.UserName,
                              u.ContactNo,
                              ServiceName = s.ServiceName
                          }).ToList();

            var addresses = LatestAddresses(db, others.Select(o => o.UserId).ToList());
            var invitations = CurrentAlternateInvitations(db)
                .Where(i => i.RequesterId == userId)
                .Select(i => new
                {
                    i.InviteeId,
                    i.Status
                })
                .ToList();

            foreach (var o in others)
            {
                // jis provider ka address nahi, wo list mein nahi aata
                if (!addresses.TryGetValue(o.UserId, out var address) || (address.Latitude == 0 && address.Longitude == 0))
                {
                    continue;
                }

                double distance = DistanceKm(
                    (double)myAddress.Latitude, (double)myAddress.Longitude,
                    (double)address.Latitude, (double)address.Longitude);

                if (distance > (searchRadiusKm ?? me.ServiceRadiusKm))
                {
                    continue;
                }

                var invitation = invitations.FirstOrDefault(i => i.InviteeId == o.UserId);

                result.Add(new NearbyProvider
                {
                    UserId = o.UserId,
                    Name = o.UserName,
                    Phone = o.ContactNo,
                    Address = JoinAddress(address),
                    ServiceName = o.ServiceName,
                    SameService = o.ServiceId == me.ServiceId,
                    InvitationStatus = invitation?.Status,
                    DistanceKm = Math.Round(distance, 2),
                    RadiusKm = me.ServiceRadiusKm
                });
            }

            return result
                .OrderByDescending(p => p.SameService)
                .ThenBy(p => p.DistanceKm)
                .Take(50)
                .ToList();
        }
    }

    // Ek qareebi provider ki details (JSON ka naam: userId, name, phone, ...)
    public class NearbyProvider
    {
        public int UserId { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string Address { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public bool SameService { get; set; }
        public string? InvitationStatus { get; set; }
        public double DistanceKm { get; set; }
        public int RadiusKm { get; set; }
    }
}


