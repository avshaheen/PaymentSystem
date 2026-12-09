using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Application.Interfaces;

// Read side. Lists and reports don't need to load aggregates, so they go straight to read models.
public interface IPaymentQueries
{
    // Returns null when the payment doesn't exist or the caller isn't allowed to see it.
    Task<PaymentDetailVM?> GetPaymentAsync(long paymentId, long userId, bool canViewAllPayments, CancellationToken cancellationToken = default);

    Task<PagedList<PaymentVM>> GetPaymentsAsync(long userId, bool canViewAllPayments, PaymentStatus? status, Paging paging, CancellationToken cancellationToken = default);

    // Runs the dbo.usp_GetDailyPaymentReport stored procedure.
    Task<List<DailyPaymentReportVM>> GetDailyPaymentReportAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
