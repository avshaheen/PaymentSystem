using Microsoft.Extensions.Logging;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Constants;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Enums;
using PaymentSystem.Domain.Repositories;
using PaymentSystem.Domain.ValueObjects;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PaymentSystem.Application.Services;

public class PaymentService
{
    private const int MaxIdempotencyKeyLength = 100;
    private const int RetryBatchSize = 100;

    private readonly IPaymentRepository paymentRepository;
    private readonly IPaymentProviderRepository providerRepository;
    private readonly IPaymentQueries paymentQueries;
    private readonly IPaymentQueue paymentQueue;
    private readonly IUnitOfWork unitOfWork;
    private readonly ILogger<PaymentService> logger;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IPaymentProviderRepository providerRepository,
        IPaymentQueries paymentQueries,
        IPaymentQueue paymentQueue,
        IUnitOfWork unitOfWork,
        ILogger<PaymentService> logger)
    {
        this.paymentRepository = paymentRepository;
        this.providerRepository = providerRepository;
        this.paymentQueries = paymentQueries;
        this.paymentQueue = paymentQueue;
        this.unitOfWork = unitOfWork;
        this.logger = logger;
    }

    public async Task<ServiceReply<PaymentVM>> CreatePaymentAsync(
        long userId,
        CreatePaymentVM model,
        string? idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        idempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (idempotencyKey is { Length: > MaxIdempotencyKeyLength })
        {
            return ServiceReply<PaymentVM>.Failure(
                ReplyCode.InvalidIdempotencyKey,
                $"Idempotency-Key must be {MaxIdempotencyKeyLength} characters or fewer.");
        }

        var currency = model.Currency.Trim().ToUpperInvariant();
        var requestHash = idempotencyKey is null
            ? null
            : ComputeRequestHash(model.ProviderId, model.Amount, currency);

        // A retried request with the same key gets the payment that was created the first time.
        if (idempotencyKey is not null)
        {
            var replay = await TryReplayAsync(userId, idempotencyKey, requestHash!, cancellationToken);
            if (replay is not null)
                return replay;
        }

        if (!Currencies.IsSupported(currency))
        {
            return ServiceReply<PaymentVM>.Failure(ReplyCode.InvalidCurrency, $"Currency '{model.Currency}' is not supported.");
        }
        if (model.Amount <= 0 || model.Amount > Money.MaxAmount || decimal.Round(model.Amount, Money.MaxDecimalPlaces) != model.Amount)
        {
            return ServiceReply<PaymentVM>.Failure(
                ReplyCode.InvalidAmount,
                $"Amount must be greater than zero with at most {Money.MaxDecimalPlaces} decimal places.");
        }

        var provider = await providerRepository.GetByIdAsync(model.ProviderId, cancellationToken);
        if (provider is null)
        {
            return ServiceReply<PaymentVM>.Failure(ReplyCode.ProviderNotFound, $"Payment provider {model.ProviderId} was not found.");
        }
        if (!provider.IsActive)
        {
            return ServiceReply<PaymentVM>.Failure(ReplyCode.ProviderInactive, $"Payment provider '{provider.Code}' is not active.");
        }
        if (!provider.SupportsCurrency(currency))
        {
            return ServiceReply<PaymentVM>.Failure(
                ReplyCode.CurrencyNotSupportedByProvider,
                $"Payment provider '{provider.Code}' does not support {currency}.");
        }

        var payment = Payment.Create(
            userId,
            provider,
            Money.Create(model.Amount, currency),
            idempotencyKey,
            requestHash);

        paymentRepository.Add(payment);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException) when (idempotencyKey is not null)
        {
            // Two requests with the same key arrived at the same time and the other one won.
            unitOfWork.DiscardChanges();

            var replay = await TryReplayAsync(userId, idempotencyKey, requestHash!, cancellationToken);
            if (replay is not null)
                return replay;

            throw;
        }

        // Queued only after the save, so the worker never picks up a payment that isn't in the database.
        await paymentQueue.EnqueueAsync(payment.Id, cancellationToken);

        logger.LogInformation("Payment {PaymentId} created by user {UserId} for {Money}", payment.Id, userId, payment.Money);

        return ServiceReply<PaymentVM>.Success(PaymentVM.From(payment, provider.Name), ReplyCode.PaymentCreated);
    }

    public async Task<ServiceReply<PaymentDetailVM>> GetPaymentAsync(
        long paymentId,
        long userId,
        bool canViewAllPayments,
        CancellationToken cancellationToken = default)
    {
        // Someone else's payment comes back as "not found", so we don't even reveal that it exists.
        var payment = await paymentQueries.GetPaymentAsync(paymentId, userId, canViewAllPayments, cancellationToken);

        return payment is null
            ? ServiceReply<PaymentDetailVM>.Failure(ReplyCode.PaymentNotFound, $"Payment {paymentId} was not found.")
            : ServiceReply<PaymentDetailVM>.Success(payment);
    }

    public async Task<ServiceReply<PagedList<PaymentVM>>> GetPaymentsAsync(
        long userId,
        bool canViewAllPayments,
        PaymentStatus? status,
        Paging paging,
        CancellationToken cancellationToken = default)
    {
        var payments = await paymentQueries.GetPaymentsAsync(userId, canViewAllPayments, status, paging, cancellationToken);

        return ServiceReply<PagedList<PaymentVM>>.Success(payments);
    }

    public async Task<ServiceReply<PaymentVM>> RetryPaymentAsync(
        long paymentId,
        long adminUserId,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (payment is null)
        {
            return ServiceReply<PaymentVM>.Failure(ReplyCode.PaymentNotFound, $"Payment {paymentId} was not found.");
        }
        if (payment.Status != PaymentStatus.Failed)
        {
            return ServiceReply<PaymentVM>.Failure(
                ReplyCode.PaymentNotRetryable,
                $"Only failed payments can be retried. Payment {paymentId} is {payment.Status}.");
        }

        payment.RetryManually(adminUserId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await paymentQueue.EnqueueAsync(payment.Id, cancellationToken);

        logger.LogInformation("Payment {PaymentId} re-triggered by admin {AdminUserId}", paymentId, adminUserId);

        var provider = await providerRepository.GetByIdAsync(payment.ProviderId, cancellationToken);
        return ServiceReply<PaymentVM>.Success(PaymentVM.From(payment, provider?.Name ?? string.Empty), ReplyCode.PaymentRetryQueued);
    }

    // Used by the recurring job. Returns how many payments were sent back to the queue.
    public async Task<int> ScheduleAutomaticRetriesAsync(CancellationToken cancellationToken = default)
    {
        var paymentIds = await paymentRepository.GetIdsDueForRetryAsync(DateTimeOffset.UtcNow, RetryBatchSize, cancellationToken);

        var scheduledCount = 0;
        foreach (var paymentId in paymentIds)
        {
            var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
            if (payment is null || !payment.CanBeRetriedAutomatically(DateTimeOffset.UtcNow))
                continue;

            payment.ScheduleAutomaticRetry();

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await paymentQueue.EnqueueAsync(payment.Id, cancellationToken);
                scheduledCount++;
            }
            catch (ConcurrencyConflictException)
            {
                // Changed by someone else in the meantime (e.g. an admin retry). Leave it.
                unitOfWork.DiscardChanges();
            }
        }

        return scheduledCount;
    }

    // Called once when the app starts.
    public async Task RequeueAfterRestartAsync(CancellationToken cancellationToken = default)
    {
        // Still "Processing" means the app stopped in the middle of it, so put it back to Pending.
        var interruptedIds = await paymentRepository.GetIdsByStatusAsync(PaymentStatus.Processing, cancellationToken);
        foreach (var paymentId in interruptedIds)
        {
            var payment = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
            payment!.ResetAfterRestart();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Everything Pending goes back on the in-memory queue, which was empty after the restart.
        var pendingIds = await paymentRepository.GetIdsByStatusAsync(PaymentStatus.Pending, cancellationToken);
        foreach (var paymentId in pendingIds)
        {
            await paymentQueue.EnqueueAsync(paymentId, cancellationToken);
        }

        if (interruptedIds.Count > 0 || pendingIds.Count > 0)
        {
            logger.LogInformation("After restart: {Interrupted} interrupted payment(s) reset, {Pending} pending payment(s) queued",
                interruptedIds.Count, pendingIds.Count);
        }
    }

    private async Task<ServiceReply<PaymentVM>?> TryReplayAsync(
        long userId,
        string idempotencyKey,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var existing = await paymentRepository.GetByIdempotencyKeyAsync(userId, idempotencyKey, cancellationToken);
        if (existing is null)
            return null;

        if (existing.RequestHash != requestHash)
        {
            return ServiceReply<PaymentVM>.Failure(
                ReplyCode.IdempotencyKeyReused,
                "This Idempotency-Key was already used with a different request.");
        }

        var provider = await providerRepository.GetByIdAsync(existing.ProviderId, cancellationToken);
        return ServiceReply<PaymentVM>.Success(PaymentVM.From(existing, provider?.Name ?? string.Empty), ReplyCode.PaymentReplayed);
    }

    private static string ComputeRequestHash(int providerId, decimal amount, string currency)
    {
        var canonical = string.Join('|',
            providerId.ToString(CultureInfo.InvariantCulture),
            amount.ToString("0.00", CultureInfo.InvariantCulture),
            currency);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
