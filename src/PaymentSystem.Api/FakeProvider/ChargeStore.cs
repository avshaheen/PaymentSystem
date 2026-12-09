using System.Collections.Concurrent;

namespace PaymentSystem.Api.FakeProvider;

// Remembers successful charges per Idempotency-Key, so the same payment is never charged twice.
// Declines and errors are not stored, so a retry with the same key gets a fresh attempt.
public class ChargeStore
{
    private readonly ConcurrentDictionary<string, ChargeResponse> charges = new();

    public ChargeResponse? Get(string idempotencyKey)
        => charges.TryGetValue(idempotencyKey, out var response) ? response : null;

    // If two requests with the same key race, both get the first stored answer.
    public ChargeResponse GetOrAdd(string idempotencyKey, ChargeResponse response)
        => charges.GetOrAdd(idempotencyKey, response);
}
