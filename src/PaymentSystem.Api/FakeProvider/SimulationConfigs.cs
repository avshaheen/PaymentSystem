namespace PaymentSystem.Api.FakeProvider;

public class SimulationConfigs
{
    public string ApiKey { get; set; } = string.Empty;

    public int MinLatencyMilliseconds { get; set; } = 100;
    public int MaxLatencyMilliseconds { get; set; } = 800;

    // Chances between 0 and 1
    public double TransientFailureRate { get; set; } = 0.15;
    public double TimeoutRate { get; set; } = 0.05;
    public double DeclineRate { get; set; } = 0.10;

    // How long a "timeout" hangs; longer than the client's attempt timeout.
    public int TimeoutDelaySeconds { get; set; } = 10;
}
