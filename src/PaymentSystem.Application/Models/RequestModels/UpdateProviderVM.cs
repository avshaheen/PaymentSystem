using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Application.Models.RequestModels;

public class UpdateProviderVM
{
    /// <example>FakePay Gateway</example>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <example>["USD", "EUR", "GBP", "AED"]</example>
    [Required]
    [MinLength(1)]
    public List<string> SupportedCurrencies { get; set; } = new();

    public bool IsActive { get; set; }
}
