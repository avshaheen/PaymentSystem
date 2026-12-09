namespace PaymentSystem.Api.FakeProvider;

public class ChargeRequest
{
    public string Reference { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
}

public class ChargeResponse
{
    public string ChargeId { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; }
}

public enum SimulatedOutcome
{
    Succeeded,
    Declined,
    TransientError,
    Timeout
}
