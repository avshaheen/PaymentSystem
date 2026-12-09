using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Constants;
using System.Globalization;

namespace PaymentSystem.Domain.ValueObjects;

public sealed class Money : IEquatable<Money>
{
    public const int MaxDecimalPlaces = 2;
    public const decimal MaxAmount = 1_000_000_000m;

    // for EF Core
    private Money()
    {
        Currency = string.Empty;
    }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; }

    public static Money Create(decimal amount, string currency)
    {
        if (amount <= 0)
            throw new DomainException("Amount must be greater than zero.");
        if (amount > MaxAmount)
            throw new DomainException("Amount is too large.");
        if (decimal.Round(amount, MaxDecimalPlaces) != amount)
            throw new DomainException($"Amount cannot have more than {MaxDecimalPlaces} decimal places.");
        if (!Currencies.IsSupported(currency))
            throw new DomainException($"Currency '{currency}' is not supported.");

        return new Money(amount, currency.Trim().ToUpperInvariant());
    }

    public bool Equals(Money? other)
        => other is not null && Amount == other.Amount && Currency == other.Currency;

    public override bool Equals(object? obj) => Equals(obj as Money);

    public override int GetHashCode() => HashCode.Combine(Amount, Currency);

    public override string ToString()
        => $"{Amount.ToString("0.00", CultureInfo.InvariantCulture)} {Currency}";
}
