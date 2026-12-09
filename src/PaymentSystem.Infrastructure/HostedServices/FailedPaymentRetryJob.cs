using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentSystem.Application.Configurations;
using PaymentSystem.Application.Services;

namespace PaymentSystem.Infrastructure.HostedServices;

// Every X minutes: send failed payments that still have attempts left (max 3) back to the queue.
public class FailedPaymentRetryJob : BackgroundService
{
    private readonly IServiceProvider serviceProvider;
    private readonly PaymentProcessingConfigs configs;
    private readonly ILogger<FailedPaymentRetryJob> logger;

    public FailedPaymentRetryJob(
        IServiceProvider serviceProvider,
        IOptions<PaymentProcessingConfigs> configs,
        ILogger<FailedPaymentRetryJob> logger)
    {
        this.serviceProvider = serviceProvider;
        this.configs = configs.Value;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(configs.RetryJobIntervalMinutes));

        try
        {
            do
            {
                await RetryFailedPaymentsAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // app is shutting down
        }
    }

    private async Task RetryFailedPaymentsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var paymentService = scope.ServiceProvider.GetRequiredService<PaymentService>();

            var count = await paymentService.ScheduleAutomaticRetriesAsync(stoppingToken);
            if (count > 0)
            {
                logger.LogInformation("Sent {Count} failed payment(s) back for retry", count);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Keep the timer alive even if one run fails.
            logger.LogError(ex, "Failed payment retry run failed");
        }
    }
}
