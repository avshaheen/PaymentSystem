using PaymentSystem.Application.Common;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.ResponseModels;

namespace PaymentSystem.Application.Services;

public class ReportService
{
    private const int MaxReportDays = 366;

    private readonly IPaymentQueries paymentQueries;

    public ReportService(IPaymentQueries paymentQueries)
    {
        this.paymentQueries = paymentQueries;
    }

    public async Task<ServiceReply<List<DailyPaymentReportVM>>> GetDailyPaymentReportAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (from > to)
        {
            return ServiceReply<List<DailyPaymentReportVM>>.Failure(ReplyCode.InvalidDateRange, "'from' must be on or before 'to'.");
        }
        if (to.DayNumber - from.DayNumber + 1 > MaxReportDays)
        {
            return ServiceReply<List<DailyPaymentReportVM>>.Failure(ReplyCode.InvalidDateRange, $"The range cannot be longer than {MaxReportDays} days.");
        }

        var rows = await paymentQueries.GetDailyPaymentReportAsync(from, to, cancellationToken);

        return ServiceReply<List<DailyPaymentReportVM>>.Success(rows);
    }
}
