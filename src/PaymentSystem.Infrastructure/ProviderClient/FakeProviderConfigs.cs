namespace PaymentSystem.Infrastructure.ProviderClient;

public class FakeProviderConfigs
{
    public string BaseUrl { get; set; } = "http://localhost:5080/fake-provider/";
    public string ApiKey { get; set; } = string.Empty;

    // Timeout for one HTTP attempt.
    public int AttemptTimeoutSeconds { get; set; } = 3;

    // Timeout for the whole call, retries included.
    public int TotalTimeoutSeconds { get; set; } = 20;

    public int MaxRetryAttempts { get; set; } = 3;

    // First retry waits this long, then it grows exponentially.
    public int RetryBaseDelayMilliseconds { get; set; } = 500;
}
