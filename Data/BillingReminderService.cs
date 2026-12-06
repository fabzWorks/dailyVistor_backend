using System.Data;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Data
{
    public class BillingReminderService(IServiceScopeFactory scopeFactory, ILogger<BillingReminderService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            do
            {
                try
                {
                    var today = DateTime.Today;
                    using var scope = scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var candidates = await db.Subscriptions
                        .Where(s => s.Status != "COMPLETED" && s.CancellationRequestedAt == null &&
                            (s.StartDate ?? s.CreatedAt) < today)
                        .Select(s => s.SubscriptionId).ToListAsync(stoppingToken);

                    foreach (int id in candidates)
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        using var transaction = db.Database.BeginTransaction(IsolationLevel.ReadCommitted);
                        var sub = BillingCycles.LockSubscription(db, id);
                        if (sub is { CancellationRequestedAt: null }) BillingCycles.Generate(db, sub, today);
                        transaction.Commit();
                        db.ChangeTracker.Clear();
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception error)
                {
                    logger.LogError(error, "Could not generate payment reminders");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
