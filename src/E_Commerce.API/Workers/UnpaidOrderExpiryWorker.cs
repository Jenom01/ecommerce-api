using E_Commerce.Application.Payments;

namespace E_Commerce.API.Workers;

/// <summary>
/// Runs every few minutes and cancels unpaid orders that are older than the timeout, together with their Stripe payment.
/// Safe to run on several servers at once: each cancel is guarded by the order's row version and the Stripe call is idempotent.
/// Every error is caught and logged, because an exception that escapes a BackgroundService stops the whole application.
/// </summary>
internal sealed class UnpaidOrderExpiryWorker(IServiceScopeFactory scopeFactory, PaymentSettings settings,
    ILogger<UnpaidOrderExpiryWorker> logger) : BackgroundService
{
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(settings.ExpiryCheckInterval);

        // WaitForNextTickAsync returns false when the app is stopping.
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await CancelExpiredOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The unpaid order check failed. It will run again at the next interval.");
            }
        }
    }

    private async Task CancelExpiredOrdersAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> ids;

        using (var scope = scopeFactory.CreateScope())
            ids = await scope.ServiceProvider.GetRequiredService<IPaymentExpiryService>()
                .GetExpiredOrderIdsAsync(BatchSize, ct);

        foreach (var id in ids)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var cancelled = await scope.ServiceProvider.GetRequiredService<IPaymentExpiryService>()
                    .CancelAsync(id, ct);

                if (cancelled) logger.LogInformation("Cancelled the unpaid order {OrderId}.", id);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Includes a lost race on the row version. The order is picked up again at the next interval.
                logger.LogWarning(ex, "Could not cancel the order {OrderId}.", id);
            }
        }
    }
}