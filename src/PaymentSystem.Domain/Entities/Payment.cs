using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Enums;
using PaymentSystem.Domain.ValueObjects;

namespace PaymentSystem.Domain.Entities;

// Lifecycle: Pending -> Processing -> Completed or Failed, and Failed -> Pending on retry.
// Every change goes through a method here, so an invalid move can't happen anywhere else.
public class Payment : AggregateRoot<long>
{
    public const int MaxAttempts = 3;
    private const int MaxReasonLength = 500;

    private readonly List<PaymentStatusHistory> statusHistory = new();

    // for EF Core
    private Payment()
    {
        Money = null!;
    }

    public long UserId { get; private set; }

    // Other aggregates are referenced by id only.
    public int ProviderId { get; private set; }

    public Money Money { get; private set; }
    public PaymentStatus Status { get; private set; }

    public string? IdempotencyKey { get; private set; }

    // Hash of the request body, to spot the same key being reused for a different request.
    public string? RequestHash { get; private set; }

    public int AttemptCount { get; private set; }
    public DateTimeOffset? NextRetryAt { get; private set; }

    public string? ProviderReference { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset? UpdateTime { get; private set; }
    public byte[] RowVersion { get; private set; } = null!;

    public IReadOnlyCollection<PaymentStatusHistory> StatusHistory => statusHistory.AsReadOnly();

    public static Payment Create(
        long userId,
        PaymentProvider provider,
        Money money,
        string? idempotencyKey,
        string? requestHash)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(money);

        if (userId <= 0)
            throw new DomainException("A payment must belong to a user.");
        if (!provider.IsActive)
            throw new DomainException($"Payment provider '{provider.Code}' is not active.");
        if (!provider.SupportsCurrency(money.Currency))
            throw new DomainException($"Payment provider '{provider.Code}' does not support {money.Currency}.");

        var payment = new Payment
        {
            UserId = userId,
            ProviderId = provider.Id,
            Money = money,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            Status = PaymentStatus.Pending
        };
        payment.statusHistory.Add(new PaymentStatusHistory(null, PaymentStatus.Pending, "Payment created", userId));

        return payment;
    }

    // Always the same for a payment, so the provider can never charge it twice.
    public string GetProviderIdempotencyKey() => $"payment-{Id}";

    public bool CanBeRetriedAutomatically(DateTimeOffset now)
        => Status == PaymentStatus.Failed
            && AttemptCount < MaxAttempts
            && NextRetryAt.HasValue
            && NextRetryAt.Value <= now;

    public void StartProcessing()
    {
        EnsureStatus(PaymentStatus.Pending, "start processing");

        AttemptCount++;
        NextRetryAt = null;

        ChangeStatus(PaymentStatus.Processing, $"Processing attempt {AttemptCount}", null);
    }

    public void Complete(string providerReference)
    {
        EnsureStatus(PaymentStatus.Processing, "complete");
        if (string.IsNullOrWhiteSpace(providerReference))
            throw new DomainException("Provider reference is required to complete a payment.");

        ProviderReference = providerReference;
        FailureReason = null;

        ChangeStatus(PaymentStatus.Completed, "Charge confirmed by provider", null);
    }

    // isRetryable = true for timeouts / provider errors, false when the provider declined.
    public void Fail(string reason, bool isRetryable, TimeSpan retryDelay, string? providerReference = null)
    {
        EnsureStatus(PaymentStatus.Processing, "fail");

        FailureReason = Truncate(string.IsNullOrWhiteSpace(reason) ? "Unknown failure" : reason);
        ProviderReference = providerReference ?? ProviderReference;
        NextRetryAt = isRetryable && AttemptCount < MaxAttempts
            ? DateTimeOffset.UtcNow.Add(retryDelay)
            : null;

        ChangeStatus(PaymentStatus.Failed, FailureReason, null);
    }

    // Called by the recurring retry job.
    public void ScheduleAutomaticRetry()
    {
        if (!CanBeRetriedAutomatically(DateTimeOffset.UtcNow))
            throw new DomainException("Payment is not eligible for an automatic retry.");

        NextRetryAt = null;

        ChangeStatus(PaymentStatus.Pending, $"Automatic retry (attempt {AttemptCount + 1} of {MaxAttempts})", null);
    }

    // Admin re-trigger. Allowed for any failed payment, even after the automatic attempts ran out.
    public void RetryManually(long adminUserId)
    {
        EnsureStatus(PaymentStatus.Failed, "retry");

        NextRetryAt = null;

        ChangeStatus(PaymentStatus.Pending, "Manual retry by admin", adminUserId);
    }

    // A payment still "Processing" when the app starts was cut off by a crash or restart.
    public void ResetAfterRestart()
    {
        EnsureStatus(PaymentStatus.Processing, "reset");

        ChangeStatus(PaymentStatus.Pending, "App restarted during processing, payment re-queued", null);
    }

    private void EnsureStatus(PaymentStatus expected, string action)
    {
        if (Status != expected)
            throw new DomainException($"Cannot {action} a payment that is {Status}.");
    }

    private void ChangeStatus(PaymentStatus newStatus, string? reason, long? changedByUserId)
    {
        var oldStatus = Status;
        Status = newStatus;
        UpdateTime = DateTimeOffset.UtcNow;

        statusHistory.Add(new PaymentStatusHistory(oldStatus, newStatus, Truncate(reason), changedByUserId));
    }

    private static string? Truncate(string? value)
        => value is { Length: > MaxReasonLength } ? value[..MaxReasonLength] : value;
}
