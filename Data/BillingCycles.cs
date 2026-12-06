using System.Globalization;
using fyp2.Controllers;
using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Data
{
    public static class BillingCycles
    {
        public static SubscriptionEntity? LockSubscription(AppDbContext db, int subscriptionId) =>
            db.Subscriptions.FromSqlInterpolated(
                $"SELECT * FROM Subscription WHERE subscription_id = {subscriptionId} FOR UPDATE")
                .AsEnumerable().SingleOrDefault();

        public static bool HasClosedDay(AppDbContext db, int subscriptionId, DateTime day) =>
            db.PaymentCycles.Any(c => c.SubscriptionId == subscriptionId &&
                c.PeriodStart <= day && c.PeriodEnd > day);

        public static void Generate(AppDbContext db, SubscriptionEntity sub, DateTime today)
        {
            if (sub.Status == "COMPLETED") return;
            var firstDay = (sub.StartDate ?? sub.CreatedAt)?.Date;
            if (firstDay == null) return;

            var finalDay = sub.CancellationRequestedAt?.Date;
            var cutoff = finalDay?.AddDays(1) ?? today;
            var existing = db.PaymentCycles.Where(c => c.SubscriptionId == sub.SubscriptionId)
                .OrderBy(c => c.PeriodStart).ToList();
            int index = existing.Count;
            if (existing.LastOrDefault()?.IsFinal == true) return;

            var from = firstDay.Value.AddMonths(index);
            if (from >= cutoff || (finalDay == null && from >= today) ||
                (finalDay == null && firstDay.Value.AddMonths(index + 1) > cutoff)) return;

            var confirmedCalendarMonths = db.Payments
                .Where(p => p.SubscriptionId == sub.SubscriptionId && p.Status == "PAID" && p.ConfirmedByProvider)
                .Select(p => p.BillingMonth).ToHashSet();
            var completedDays = db.Attendances
                .Where(a => a.SubscriptionId == sub.SubscriptionId && a.AttendanceDate >= from &&
                    a.AttendanceDate < cutoff && !a.IsSkipped && (a.Status == "PRESENT" || a.Status == "LATE"))
                .Select(a => a.AttendanceDate).Distinct().ToList()
                .Where(day => !confirmedCalendarMonths.Contains(day.ToString("yyyy-MM", CultureInfo.InvariantCulture)))
                .ToList();
            var groups = ScheduleLogic.GroupsOfSubscription(sub.Schedule, sub.VisitTime, sub.VisitEndTime, sub.GroupsJson);
            var prices = Helpers.PriceMap(db, sub.ProviderId);
            var newCycles = new List<PaymentCycleEntity>();

            while (from < cutoff)
            {
                var anniversary = firstDay.Value.AddMonths(index + 1);
                if (anniversary > cutoff && finalDay == null) break;

                var end = anniversary > cutoff ? cutoff : anniversary;
                var dates = completedDays.Where(d => d >= from && d < end).ToList();
                var amount = Math.Round(dates.Sum(day => RateForDay(groups, prices, sub.DailyRate, day)), 2);
                var cycle = new PaymentCycleEntity
                {
                    SubscriptionId = sub.SubscriptionId,
                    PeriodStart = from,
                    PeriodEnd = end,
                    PresentDays = dates.Count,
                    TotalAmount = amount,
                    Status = amount > 0 ? "DUE" : "PAID",
                    IsFinal = finalDay != null && end == cutoff
                };
                db.PaymentCycles.Add(cycle);
                newCycles.Add(cycle);
                index++;
                from = end;
            }

            db.SaveChanges();
            foreach (var cycle in newCycles.Where(c => c.Status == "DUE"))
            {
                AddNotice(db, sub.ResidentId, cycle, "PAYMENT_DUE",
                    cycle.IsFinal ? "Final payment due" : "Monthly payment due",
                    $"Rs. {cycle.TotalAmount:N2} for {cycle.PresentDays} service day(s) from {cycle.PeriodStart:dd MMM yyyy} to {cycle.PeriodEnd.AddDays(-1):dd MMM yyyy}.");
            }
            db.SaveChanges();
        }

        public static decimal RateForDay(IEnumerable<RequestGroup> groups, IReadOnlyDictionary<string, decimal> prices,
            decimal dailyRate, DateTime date)
        {
            string day = date.ToString("ddd", CultureInfo.InvariantCulture);
            decimal rate = groups.Where(group => group.Days.Contains(day))
                .SelectMany(group => group.Items)
                .Sum(item => prices.GetValueOrDefault(ScheduleLogic.NormalizeProduct(item.ProductName)) * item.Quantity);
            return rate > 0 ? rate : Math.Max(0, dailyRate);
        }

        public static void AddNotice(AppDbContext db, int userId, PaymentCycleEntity cycle, string type, string title, string message)
        {
            db.Notifications.Add(new NotificationEntity
            {
                UserId = userId,
                PaymentCycleId = cycle.PaymentCycleId,
                Type = type,
                Title = title,
                Message = message
            });
        }

        public static bool FinishCancellation(AppDbContext db, SubscriptionEntity sub)
        {
            if (sub.Status == "COMPLETED" || sub.CancellationRequestedAt == null ||
                db.PaymentCycles.Any(c => c.SubscriptionId == sub.SubscriptionId && c.Status != "PAID"))
            {
                return false;
            }

            sub.Status = "COMPLETED";
            Helpers.AddNotification(db, sub.ResidentId, "Subscription cancelled",
                "Your subscription was cancelled after all service charges were cleared.", "PAYMENT");
            int providerUserId = db.ServiceProviders.Where(p => p.ProviderId == sub.ProviderId)
                .Select(p => p.UserId).First();
            Helpers.AddNotification(db, providerUserId, "Subscription cancelled",
                "The resident's subscription has ended and all service charges are cleared.", "PAYMENT");
            return true;
        }
    }
}
