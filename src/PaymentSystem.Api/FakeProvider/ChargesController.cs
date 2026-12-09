using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace PaymentSystem.Api.FakeProvider;

// Service B: a simulated external payment provider.
// It's hosted in this app so there is only one project to run, but the payment worker still
// calls it over HTTP through the typed HttpClient, exactly like a real external API.
[Route("fake-provider/[controller]")]
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class ChargesController : ControllerBase
{
    private readonly ChargeStore chargeStore;
    private readonly SimulationConfigs configs;
    private readonly ILogger<ChargesController> logger;

    public ChargesController(
        ChargeStore chargeStore,
        IOptions<SimulationConfigs> configs,
        ILogger<ChargesController> logger)
    {
        this.chargeStore = chargeStore;
        this.configs = configs.Value;
        this.logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateCharge(
        [FromBody] ChargeRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromHeader(Name = "X-Api-Key")] string? apiKey,
        CancellationToken cancellationToken)
    {
        if (apiKey != configs.ApiKey)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid API key");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Idempotency-Key header is required");
        if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.Currency))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid charge request");

        // Already charged with this key: return that charge instead of charging again.
        var existing = chargeStore.Get(idempotencyKey);
        if (existing is not null)
            return Ok(existing);

        await Task.Delay(Random.Shared.Next(configs.MinLatencyMilliseconds, configs.MaxLatencyMilliseconds), cancellationToken);

        var outcome = Simulate(request.Amount);
        logger.LogInformation("Fake provider charge {Key} for {Amount} {Currency}: {Outcome}",
            idempotencyKey, request.Amount, request.Currency, outcome);

        if (outcome == SimulatedOutcome.TransientError)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Provider temporarily unavailable");

        if (outcome == SimulatedOutcome.Timeout)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(configs.TimeoutDelaySeconds), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The caller gave up waiting, which is the whole point of this case.
                return new EmptyResult();
            }
            return Problem(statusCode: StatusCodes.Status504GatewayTimeout, title: "Provider timed out");
        }

        var response = new ChargeResponse
        {
            ChargeId = $"ch_{Guid.NewGuid():N}",
            Reference = request.Reference,
            Status = outcome == SimulatedOutcome.Succeeded ? "succeeded" : "declined",
            FailureReason = outcome == SimulatedOutcome.Declined ? "Card declined (simulated)" : null,
            Amount = request.Amount,
            Currency = request.Currency.ToUpperInvariant(),
            ProcessedAt = DateTimeOffset.UtcNow
        };

        if (outcome == SimulatedOutcome.Declined)
            return Ok(response);

        return Ok(chargeStore.GetOrAdd(idempotencyKey, response));
    }

    private SimulatedOutcome Simulate(decimal amount)
    {
        // Fixed test amounts so each case can be triggered on purpose from Swagger:
        // x.01 = declined, x.02 = provider down, x.03 = timeout
        var cents = (int)(decimal.Truncate(amount * 100) % 100);
        switch (cents)
        {
            case 1: return SimulatedOutcome.Declined;
            case 2: return SimulatedOutcome.TransientError;
            case 3: return SimulatedOutcome.Timeout;
        }

        var roll = Random.Shared.NextDouble();
        if (roll < configs.TransientFailureRate)
            return SimulatedOutcome.TransientError;
        if (roll < configs.TransientFailureRate + configs.TimeoutRate)
            return SimulatedOutcome.Timeout;
        if (roll < configs.TransientFailureRate + configs.TimeoutRate + configs.DeclineRate)
            return SimulatedOutcome.Declined;

        return SimulatedOutcome.Succeeded;
    }
}
