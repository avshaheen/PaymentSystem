namespace PaymentSystem.Domain.Common;

public interface IUnitOfWork
{
    // Saves everything in one go.
    // Throws ConcurrencyConflictException or DuplicateKeyException instead of database specific errors.
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    // Drops tracked changes after a failed save so the next operation starts clean.
    void DiscardChanges();
}
