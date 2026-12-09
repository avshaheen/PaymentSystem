namespace PaymentSystem.Application.Models.ResponseModels;

// Property names match the columns returned by dbo.usp_GetDailyPaymentReport.
public class DailyPaymentReportVM
{
    public DateOnly Date { get; set; }
    public int ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    // Totals are split by currency; adding USD to EUR wouldn't mean anything.
    public string Currency { get; set; } = string.Empty;

    public long PaymentCount { get; set; }
    public decimal TotalAmount { get; set; }
}
