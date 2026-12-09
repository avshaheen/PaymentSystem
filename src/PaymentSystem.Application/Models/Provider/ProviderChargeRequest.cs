namespace PaymentSystem.Application.Models.Provider;

public record ProviderChargeRequest(
    string IdempotencyKey,
    string ProviderCode,
    decimal Amount,
    string Currency);
