namespace PaymentSystem.Domain.Common;

// Base class for aggregate roots (Payment, PaymentProvider, User).
// Only aggregate roots get a repository; child entities are changed through their root.
public abstract class AggregateRoot<TKey> : BaseEntity<TKey>
{
}
