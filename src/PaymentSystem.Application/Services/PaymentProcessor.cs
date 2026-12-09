using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentSystem.Application.Configurations;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.Provider;
using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Enums;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.Application.Services;

// Processes one payment. Running it twice for the same payment is safe:
// only a Pending payment can be claimed (and the claim is protected by the row version),
// and the provider always gets the same idempotency key for a payment, so it never charges twice.
public class PaymentProcessor
{
    private readonly IPaymentRepository paymentRepository;
    private readonly IPaymentProviderRepository providerRepository;
    private readonly IPaymentProviderClient providerClient;
    private readonly IUnitOfWork unitOfWork;
    private readonly PaymentProcessingConfigs configs;
    private readonly ILogger<PaymentProcessor> logger;

    public PaymentProcessor(
        IPaymentRepository paymentRepository,
        IPaymentProviderRepository providerRepository,
        IPaymentProviderClient providerClient,
        IUnitOfWork unitOfWork,
        IOptions<PaymentProcessingConfigs> configs,
        ILogger<PaymentProcessor> logger)
    {
        this.paymentRepository = paymentRepository;
        this.providerRepository = providerRepository;
        this.providerClient = providerClient;
        this.unitOfWork = unitOfWork;
        this.configs = configs.Value;
        this.logger = logger;
    }

    public async Task ProcessAsync(long paymentId, CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (payment is null)
            return;

        // Already done or being handled by someone else.
        if (payment.Status != PaymentStatus.Pending)
            return;

        var provider = await providerRepository.GetByIdAsync(payment.ProviderId, cancellationToken)
            ?? throw new InvalidOperationException($"Provider {payment.ProviderId} of payment {paymentId} does not exist.");

        payment.StartProcessing();
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another worker claimed it first.
            unitOfWork.DiscardChanges();
            return;
        }

        var request = new ProviderChargeRequest(
            payment.GetProviderIdempotencyKey(),
            provider.Code,
            payment.Money.Amount,
            payment.Money.Currency);

        try
        {
            var result = await providerClient.ChargeAsync(request, cancellationToken);

            if (result.IsSuccess)
                payment.Complete(result.ProviderReference!);
            else
                payment.Fail(result.FailureReason ?? "Declined by provider", isRetryable: false, TimeSpan.Zero, result.ProviderReference);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // App is shutting down. The payment stays Processing and is reset on the next start.
            throw;
        }
        catch (Exception ex)
        {
            // Still failing after the HttpClient's own retries: let the recurring job try later.
            payment.Fail($"Provider unavailable: {ex.Message}", isRetryable: true, TimeSpan.FromSeconds(configs.RetryDelaySeconds));
        }

        try
        {
            // Store the outcome even if shutdown started meanwhile.
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            logger.LogInformation("Payment {PaymentId} is {Status} after attempt {AttemptCount}",
                payment.Id, payment.Status, payment.AttemptCount);
        }
        catch (ConcurrencyConflictException)
        {
            logger.LogWarning("Payment {PaymentId} was changed while processing, outcome not saved", paymentId);
            unitOfWork.DiscardChanges();
        }
    }
}
