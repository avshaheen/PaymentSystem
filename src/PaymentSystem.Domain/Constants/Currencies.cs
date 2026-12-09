namespace PaymentSystem.Domain.Constants;

public static class Currencies
{
    // ISO 4217 codes we accept. All of them use 2 decimal places.
    private static readonly HashSet<string> supported = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD", "EUR", "GBP", "AED", "SAR", "QAR", "INR", "PKR", "CHF", "CAD", "AUD"
    };

    public static bool IsSupported(string? currency)
        => !string.IsNullOrWhiteSpace(currency)
            && currency.Trim().Length == 3
            && supported.Contains(currency.Trim());
}
