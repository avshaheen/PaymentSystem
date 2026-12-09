using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Application.Models.ResponseModels;

public class PaymentVM
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public int ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextRetryAt { get; set; }
    public string? ProviderReference { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreationTime { get; set; }
    public DateTimeOffset? UpdateTime { get; set; }

    public static PaymentVM From(Payment payment, string providerName)
        => new()
        {
            Id = payment.Id,
            UserId = payment.UserId,
            ProviderId = payment.ProviderId,
            ProviderName = providerName,
            Amount = payment.Money.Amount,
            Currency = payment.Money.Currency,
            Status = payment.Status,
            AttemptCount = payment.AttemptCount,
            NextRetryAt = payment.NextRetryAt,
            ProviderReference = payment.ProviderReference,
            FailureReason = payment.FailureReason,
            CreationTime = payment.CreationTime,
            UpdateTime = payment.UpdateTime
        };
}
