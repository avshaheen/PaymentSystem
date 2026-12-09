using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Domain.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdempotencyKeyAsync(long userId, string idempotencyKey, CancellationToken cancellationToken = default);

    Task<List<long>> GetIdsByStatusAsync(PaymentStatus status, CancellationToken cancellationToken = default);

    // Failed payments that still have attempts left and whose retry time has come.
    Task<List<long>> GetIdsDueForRetryAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default);

    void Add(Payment payment);
}
