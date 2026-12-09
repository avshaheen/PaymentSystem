namespace PaymentSystem.Application.Models.Provider;

public class ProviderChargeResult
{
    private ProviderChargeResult(bool isSuccess, string? providerReference, string? failureReason)
    {
        IsSuccess = isSuccess;
        ProviderReference = providerReference;
        FailureReason = failureReason;
    }

    public bool IsSuccess { get; }
    public string? ProviderReference { get; }
    public string? FailureReason { get; }

    public static ProviderChargeResult Succeeded(string providerReference)
        => new(true, providerReference, null);

    public static ProviderChargeResult Declined(string reason, string? providerReference = null)
        => new(false, providerReference, reason);
}
