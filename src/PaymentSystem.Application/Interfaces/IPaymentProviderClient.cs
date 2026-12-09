using PaymentSystem.Application.Models.Provider;

namespace PaymentSystem.Application.Interfaces;

// External payment provider (Service B).
// Returns a result when the provider gave a final answer, throws when it couldn't be reached.
public interface IPaymentProviderClient
{
    Task<ProviderChargeResult> ChargeAsync(ProviderChargeRequest request, CancellationToken cancellationToken = default);
}
