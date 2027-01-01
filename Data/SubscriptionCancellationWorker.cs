using fyp2.Controllers;

namespace fyp2.Data;

public sealed class SubscriptionCancellationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<SubscriptionCancellationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var subscriptions = scope.ServiceProvider.GetRequiredService<SubscriptionController>();
                await subscriptions.ProcessDueProviderCancellations(stoppingToken);
                await subscriptions.CloseSettledVisitorAccounts(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Could not process scheduled subscription cancellations.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
