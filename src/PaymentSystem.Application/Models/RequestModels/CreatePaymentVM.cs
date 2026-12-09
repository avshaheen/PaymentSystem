using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Application.Models.RequestModels;

public class CreatePaymentVM
{
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "ProviderId is required.")]
    public int ProviderId { get; set; }

    /// <example>150.75</example>
    [Range(typeof(decimal), "0.01", "1000000000",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    /// <example>USD</example>
    [Required]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "Currency must be a 3 letter ISO 4217 code.")]
    public string Currency { get; set; } = string.Empty;
}
