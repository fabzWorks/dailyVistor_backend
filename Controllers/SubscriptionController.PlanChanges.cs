// =====================================================
// FILE: SubscriptionController.PlanChanges.cs
// PURPOSE: Selected subscription end karne ke liye status aur payment checks istemal karo. Subscription ke stored products, daily rate ya schedule par plan update ya approval flows chalao.
// SCREEN / FEATURE: Cancel subscription, Edit subscription plan
// PARENT / CALLER: SubscriptionController.cs, Program.cs dependency injection
// RELATED FRONTEND: SubscriptionPayments.jsx, billingService.js
// BACKEND CONTROLLER: SubscriptionController.cs
// BACKEND DATA ACCESS: SubscriptionController.PlanChanges.cs, NotificationController.cs, PaymentController.cs, SubscriptionController.cs
// DATABASE TABLES: Subscription, ServiceRequest, Notification, Attendance, Payment, User, Service, ServiceProvider
// API ENDPOINTS: POST /api/subscription/{id}/cancel, POST /api/subscriptions/{id}/cancel, PUT /api/subscription/{id}/plan, PUT /api/subscriptions/{id}/plan, POST /api/subscription/{id}/plan/request, POST /api/subscriptions/{id}/plan/request, POST /api/subscription/{id}/plan/respond, POST /api/subscriptions/{id}/plan/respond
// FUNCTIONALITIES: Create, UpdateStatus, UpdatePlan, RequestPlanChange, RespondToPlanChange, CancelSubscription
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Subscription ke plan changes aur delivery group data sambhalta hai.

// 🎓 BEGINNER GUIDE — SUBSCRIPTION REPOSITORY (CREATE, PLAN CHANGES & CANCEL)
// 📖 Clean modular partial file so you can find & edit code in seconds!

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class SubscriptionController
    {
        // 📌 FUNCTION 4: Create a new subscription
        // 📥 INPUT: residentId, providerId, serviceId, schedule, dailyRate, times
        // 💾 DATABASE: INSERT into Subscription table, set ServiceRequest to 'ACCEPTED'
        // 📤 OUTPUT: The new subscription_id
        // 📱 USED IN SCREEN: New Subscription Creation
        // PURPOSE: Selected subscription end karne ke liye status aur payment checks istemal karo.
        // DATA SOURCE: Caller arguments (int? requestId, int residentId, int providerId, int serviceId, string productDetails, string schedule, string visitTime, string visitEndTime, decimal dailyRate) deta hai. SQL data Subscription, ServiceRequest se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → Create, SubscriptionController.cs → Cancel, NotificationController.cs → Create, PaymentController.cs → GetUnpaidSummary, SubscriptionController.cs → GetById, SubscriptionPayments.jsx → SubscriptionPayments.
        private async Task<int> InsertSubscription(int? requestId, int residentId, int providerId, int serviceId, string productDetails, string schedule, string visitTime, string visitEndTime, decimal dailyRate)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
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

        // 📌 FUNCTION 5: Pause or resume subscription
        // 📥 INPUT: subscriptionId, status ('ACTIVE', 'PAUSED')
        // 💾 DATABASE: Simple 1-line UPDATE
        // 📤 OUTPUT: Rows affected (1)
        // 📱 USED IN SCREEN: Pause / Resume Subscription Status
        // PURPOSE: Update Status ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (int subscriptionId, string status) deta hai. SQL data Subscription se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → UpdateStatus.
        private async Task<int> UpdateStatusSubscription(int subscriptionId, string status)
        {

            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, status));
        }

        // 📌 FUNCTION 6: Change daily plan directly
        // 📥 INPUT: subscriptionId, dailyRate, productDetails, schedule, times
        // 💾 DATABASE: Simple UPDATE
        // 📤 OUTPUT: Rows affected (1)
        // PURPOSE: Subscription ke stored products, daily rate ya schedule par plan update ya approval flows chalao.
        // DATA SOURCE: Caller arguments (int subscriptionId, decimal dailyRate, string productDetails, string? schedule = null, string? visitTime = null, string? visitEndTime = null) deta hai. SQL data Subscription se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → UpdatePlan, SubscriptionController.cs → RequestPlanChange, SubscriptionController.cs → RespondToPlanChange.
        private async Task<int> UpdatePlanSubscription(int subscriptionId, decimal dailyRate, string productDetails, string? schedule = null, string? visitTime = null, string? visitEndTime = null)
        {

            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.DailyRate, dailyRate)
                    .SetProperty(row => row.ProductDetails, productDetails)
                    .SetProperty(row => row.Schedule, row => (schedule ?? row.Schedule))
                    .SetProperty(row => row.VisitTime, row => (visitTime ?? row.VisitTime))
                    .SetProperty(row => row.VisitEndTime, row => (visitEndTime ?? row.VisitEndTime)));
        }

        // 📌 FUNCTION 7: Resident requests a permanent plan change
        // 📥 INPUT: subscriptionId, dailyRate, productDetails
        // 💾 DATABASE: Sets pending values awaiting provider approval
        // 📤 OUTPUT: Rows affected (1)
        // 📱 USED IN SCREEN: Provider Record -> Request Ongoing Plan Change
        // PURPOSE: Subscription ke stored products, daily rate ya schedule par plan update ya approval flows chalao.
        // DATA SOURCE: Caller arguments (int subscriptionId, decimal dailyRate, string productDetails) deta hai. SQL data Subscription se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → RequestPlanChange, SubscriptionController.cs → UpdatePlan, SubscriptionController.cs → RespondToPlanChange.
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

        // 📌 FUNCTION 8: Provider or Resident responds to plan change request
        // 📥 INPUT: subscriptionId, action ("APPROVE", "COUNTER", "DECLINE")
        // 💾 DATABASE: Simple if/else logic
        // 📤 OUTPUT: Rows affected (1)
        // 📱 USED IN SCREEN: Resident Record -> Respond to Plan Change Request
        // PURPOSE: Subscription ke stored products, daily rate ya schedule par plan update ya approval flows chalao.
        // DATA SOURCE: Caller arguments (int subscriptionId, string action, decimal? counterDailyRate = null, string? counterProductDetails = null, string? notes = null) deta hai. SQL data Subscription se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → RespondToPlanChange, SubscriptionController.cs → UpdatePlan, SubscriptionController.cs → RequestPlanChange.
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

        // 📌 FUNCTION 9: Cancel subscription
        // 📥 INPUT: subscriptionId
        // 💾 DATABASE: 1-line UPDATE setting status to 'CANCELLED'
        // 📤 OUTPUT: Rows affected (1)
        // 📱 USED IN SCREEN: Resident Record & Provider Record -> Cancel Subscription
        // PURPOSE: Selected subscription end karne ke liye status aur payment checks istemal karo.
        // DATA SOURCE: Caller arguments (int subscriptionId) deta hai. SQL data Subscription se aata ya us mein jata hai.
        // RELATED FILES: SubscriptionController.cs → Cancel, NotificationController.cs → Create, PaymentController.cs → GetUnpaidSummary, SubscriptionController.cs → GetById, SubscriptionPayments.jsx → SubscriptionPayments, SubscriptionPayments.jsx → SubscriptionPayments view.
        private async Task<int> CancelSubscription(int subscriptionId)
        {

            return await _context.Subscriptions
                .Where(row => row.SubscriptionId == subscriptionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "CANCELLED"));
        }
    }
}
