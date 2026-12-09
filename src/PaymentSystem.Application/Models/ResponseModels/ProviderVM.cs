using PaymentSystem.Domain.Entities;

namespace PaymentSystem.Application.Models.ResponseModels;

public class ProviderVM
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<string> SupportedCurrencies { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTimeOffset CreationTime { get; set; }
    public DateTimeOffset? UpdateTime { get; set; }

    public static ProviderVM From(PaymentProvider provider)
        => new()
        {
            Id = provider.Id,
            Code = provider.Code,
            Name = provider.Name,
            SupportedCurrencies = provider.GetSupportedCurrencies().ToList(),
            IsActive = provider.IsActive,
            CreationTime = provider.CreationTime,
            UpdateTime = provider.UpdateTime
        };
}
