using Microsoft.EntityFrameworkCore;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Enums;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.DataAccess.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext dbContext;

    public PaymentRepository(PaymentDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<Payment?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => dbContext.Payments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Payment?> GetByIdempotencyKeyAsync(long userId, string idempotencyKey, CancellationToken cancellationToken = default)
        => dbContext.Payments.FirstOrDefaultAsync(x => x.UserId == userId && x.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<List<long>> GetIdsByStatusAsync(PaymentStatus status, CancellationToken cancellationToken = default)
        => dbContext.Payments
            .AsNoTracking()
            .Where(x => x.Status == status)
            .OrderBy(x => x.Id)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    public Task<List<long>> GetIdsDueForRetryAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default)
        => dbContext.Payments
            .AsNoTracking()
            .Where(x => x.Status == PaymentStatus.Failed
                && x.AttemptCount < Payment.MaxAttempts
                && x.NextRetryAt != null
                && x.NextRetryAt <= now)
            .OrderBy(x => x.NextRetryAt)
            .Select(x => x.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public void Add(Payment payment) => dbContext.Payments.Add(payment);
}
