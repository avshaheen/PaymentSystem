namespace PaymentSystem.Application.Configurations;

public class PaymentProcessingConfigs
{
    // The "every X minutes" of the recurring retry job.
    public double RetryJobIntervalMinutes { get; set; } = 1;

    // Wait time after a temporary failure before the retry job may pick the payment up.
    public int RetryDelaySeconds { get; set; } = 30;
}
