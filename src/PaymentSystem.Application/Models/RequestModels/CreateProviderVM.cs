using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Application.Models.RequestModels;

public class CreateProviderVM
{
    /// <example>NEWPAY</example>
    [Required]
    [StringLength(50, MinimumLength = 2)]
    [RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "Code may only contain letters, digits, '_' and '-'.")]
    public string Code { get; set; } = string.Empty;

    /// <example>NewPay Gateway</example>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <example>["USD", "EUR"]</example>
    [Required]
    [MinLength(1)]
    public List<string> SupportedCurrencies { get; set; } = new();

    public bool IsActive { get; set; } = true;
}
