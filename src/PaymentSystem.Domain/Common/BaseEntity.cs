namespace PaymentSystem.Domain.Common;

public abstract class BaseEntity<TKey>
{
    public TKey Id { get; protected set; } = default!;
    public DateTimeOffset CreationTime { get; private init; } = DateTimeOffset.UtcNow;
}
