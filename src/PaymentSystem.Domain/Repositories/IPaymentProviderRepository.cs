using PaymentSystem.Domain.Entities;

namespace PaymentSystem.Domain.Repositories;

public interface IPaymentProviderRepository
{
    Task<PaymentProvider?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<PaymentProvider>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);

    void Add(PaymentProvider provider);
}
