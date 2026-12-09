namespace PaymentSystem.Domain.Common;

// A business rule was broken.
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message) { }
}

// The row was changed by someone else since it was loaded.
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message, Exception innerException)
        : base(message, innerException) { }
}

// A unique index rejected the save.
public class DuplicateKeyException : Exception
{
    public DuplicateKeyException(string message, Exception innerException)
        : base(message, innerException) { }
}
