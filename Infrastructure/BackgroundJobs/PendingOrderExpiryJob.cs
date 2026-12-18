namespace MojaSpavalica.Infrastructure.BackgroundJobs;

using MojaSpavalica.Application.Services;

// Svakih 5 minuta obrađuje istek narudžbi i ponavlja slanje kupovnih mailova.
public class PendingOrderExpiryJob : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PendingOrderExpiryJob> _logger;

    public PendingOrderExpiryJob(IServiceScopeFactory scopeFactory, ILogger<PendingOrderExpiryJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
                var expired = await orders.ExpireStalePendingOrdersAsync();

                if (expired > 0)
                    _logger.LogInformation("Isteklo {Count} Pending narudžbi.", expired);

                await orders.RetryPurchaseEmailsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Greška pri obradi isteka narudžbi ili slanju kupovnih mailova.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
