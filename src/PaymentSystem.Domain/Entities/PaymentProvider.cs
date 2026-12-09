using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Constants;

namespace PaymentSystem.Domain.Entities;

public class PaymentProvider : AggregateRoot<int>
{
    // for EF Core
    private PaymentProvider()
    {
        Code = string.Empty;
        Name = string.Empty;
        SupportedCurrencies = string.Empty;
    }

    public string Code { get; private set; }
    public string Name { get; private set; }

    // Stored as a comma separated list, e.g. "USD,EUR,AED"
    public string SupportedCurrencies { get; private set; }

    public bool IsActive { get; private set; }
    public DateTimeOffset? UpdateTime { get; private set; }

    public static PaymentProvider Create(string code, string name, IEnumerable<string> supportedCurrencies, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Provider code is required.");

        var provider = new PaymentProvider
        {
            Code = code.Trim().ToUpperInvariant(),
            IsActive = isActive
        };
        provider.SetDetails(name, supportedCurrencies);

        return provider;
    }

    public void Update(string name, IEnumerable<string> supportedCurrencies, bool isActive)
    {
        SetDetails(name, supportedCurrencies);
        IsActive = isActive;
        UpdateTime = DateTimeOffset.UtcNow;
    }

    public IReadOnlyList<string> GetSupportedCurrencies()
        => SupportedCurrencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool SupportsCurrency(string currency)
        => GetSupportedCurrencies().Contains(currency.Trim(), StringComparer.OrdinalIgnoreCase);

    private void SetDetails(string name, IEnumerable<string> supportedCurrencies)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Provider name is required.");

        var currencies = (supportedCurrencies ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (currencies.Count == 0)
            throw new DomainException("A provider must support at least one currency.");

        var invalidCurrency = currencies.FirstOrDefault(x => !Currencies.IsSupported(x));
        if (invalidCurrency is not null)
            throw new DomainException($"Currency '{invalidCurrency}' is not supported.");

        Name = name.Trim();
        SupportedCurrencies = string.Join(',', currencies);
    }
}
