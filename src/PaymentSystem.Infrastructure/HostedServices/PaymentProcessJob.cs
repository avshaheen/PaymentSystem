using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PaymentSystem.Application.Services;
using PaymentSystem.Infrastructure.Queues;

namespace PaymentSystem.Infrastructure.HostedServices;

// Takes payment ids from the queue and processes them one by one.
public class PaymentProcessJob : BackgroundService
{
    private readonly IServiceProvider serviceProvider;
    private readonly PaymentChannel paymentChannel;
    private readonly ILogger<PaymentProcessJob> logger;

    public PaymentProcessJob(
        IServiceProvider serviceProvider,
        PaymentChannel paymentChannel,
        ILogger<PaymentProcessJob> logger)
    {
        this.serviceProvider = serviceProvider;
        this.paymentChannel = paymentChannel;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Pick up whatever was left over from before the app was restarted.
        try
        {
            using var scope = serviceProvider.CreateScope();
            var paymentService = scope.ServiceProvider.GetRequiredService<PaymentService>();
            await paymentService.RequeueAfterRestartAsync(stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Re-queuing payments after restart failed");
        }

        try
        {
            await foreach (var paymentId in paymentChannel.Reader.ReadAllAsync(stoppingToken))
            {
                await ProcessPaymentAsync(paymentId, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // app is shutting down
        }
    }

    private async Task ProcessPaymentAsync(long paymentId, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = serviceProvider.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<PaymentProcessor>();

            await processor.ProcessAsync(paymentId, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // One broken payment shouldn't stop the others.
            logger.LogError(ex, "Processing payment {PaymentId} failed", paymentId);
        }
    }
}
