// Subscription ke plan changes aur delivery group data sambhalta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class SubscriptionController
    {
        // Nayi delivery subscription save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> InsertSubscription(int? requestId, int residentId, int providerId, int serviceId, string productDetails, string schedule, string visitTime, string visitEndTime, decimal dailyRate)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            if (await _context.LockBookableProvider(providerId) == 0) return 0;

            var subscription = new Subscription
            {
                RequestId = requestId,
                ResidentId = residentId,
                ProviderId = providerId,
                ServiceId = serviceId,
                StartDate = _context.Clock.Today,
                ProductDetails = productDetails,
                Schedule = schedule,
                VisitTime = visitTime,
                VisitEndTime = visitEndTime,
                DailyRate = dailyRate,
                Status = "ACTIVE"
            };
            _context.Subscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            if (requestId.HasValue)
            {
                await _context.ServiceRequests.Where(r => r.RequestId == requestId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Status, "ACCEPTED"));
            }

            await transaction.CommitAsync();
            return subscription.SubscriptionId;
        }

        // Subscription ka naya status save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> UpdateStatusSubscription(int subscriptionId, string status)
        {
            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, status));
        }

        // Subscription plan ke products, price aur schedule update karta hai.
        // Endpoint: Backend helper.
        private async Task<int> UpdatePlanSubscription(int subscriptionId, decimal dailyRate, string productDetails, string? schedule = null, string? visitTime = null, string? visitEndTime = null)
        {
            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.DailyRate, dailyRate)
                    .SetProperty(row => row.ProductDetails, productDetails)
                    .SetProperty(row => row.Schedule, row => schedule ?? row.Schedule)
                    .SetProperty(row => row.VisitTime, row => visitTime ?? row.VisitTime)
                    .SetProperty(row => row.VisitEndTime, row => visitEndTime ?? row.VisitEndTime));
        }

        // Subscription plan change ki request save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> RequestPlanChangeSubscription(int subscriptionId, decimal dailyRate, string productDetails)
        {
            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.PendingDailyRate, dailyRate)
                    .SetProperty(row => row.PendingProductDetails, productDetails)
                    .SetProperty(row => row.PlanChangeStatus, "REQUESTED")
                    .SetProperty(row => row.PlanChangeNotes, (string?)null)
                    .SetProperty(row => row.PlanChangeRequestedAt, _context.Clock.Now));
        }

        // Plan change request ka response save karta hai.
        // Endpoint: Backend helper.
        private async Task<int> RespondToPlanChangeSubscription(int subscriptionId, string action, decimal? counterDailyRate = null, string? counterProductDetails = null, string? notes = null)
        {
            string actionUpper = action.ToUpperInvariant();

            if (actionUpper == "APPROVE" || actionUpper == "ACCEPT")
            {
                // Accept the proposed plan: copy pending values into active values

                return await _context.Subscriptions
                    .Where(row => row.SubscriptionId == subscriptionId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.DailyRate, row => (row.PendingDailyRate ?? row.DailyRate))
                        .SetProperty(row => row.ProductDetails, row => (row.PendingProductDetails ?? row.ProductDetails))
                        .SetProperty(row => row.PendingDailyRate, (decimal?)null)
                        .SetProperty(row => row.PendingProductDetails, (string?)null)
                        .SetProperty(row => row.PlanChangeStatus, "APPROVED")
                        .SetProperty(row => row.PlanChangeNotes, notes));
            }
            else if (actionUpper == "COUNTER")
            {
                // Provider counters with another quantity/price

                return await _context.Subscriptions
                    .Where(row => row.SubscriptionId == subscriptionId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.PendingDailyRate, row => (counterDailyRate ?? row.PendingDailyRate))
                        .SetProperty(row => row.PendingProductDetails, row => (counterProductDetails ?? row.PendingProductDetails))
                        .SetProperty(row => row.PlanChangeStatus, "COUNTER_OFFER")
                        .SetProperty(row => row.PlanChangeNotes, notes)
                        .SetProperty(row => row.PlanChangeRequestedAt, _context.Clock.Now));
            }
            else if (actionUpper == "DECLINE")
            {
                // Decline the plan change

                return await _context.Subscriptions
                    .Where(row => row.SubscriptionId == subscriptionId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.PendingDailyRate, (decimal?)null)
                        .SetProperty(row => row.PendingProductDetails, (string?)null)
                        .SetProperty(row => row.PlanChangeStatus, "DECLINED")
                        .SetProperty(row => row.PlanChangeNotes, notes));
            }

            return 0;
        }

        // Subscription cancel karke cancellation ka result deta hai.
        // Endpoint: Backend helper.
        private async Task<int> CancelSubscription(int subscriptionId)
        {
            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId && row.Status != "CANCELLED")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "CANCELLED")
                    .SetProperty(row => row.CancellationEffectiveAt, (DateTime?)null)
                    .SetProperty(row => row.CancellationReplacementProviderId, (int?)null));
        }
    }
}
