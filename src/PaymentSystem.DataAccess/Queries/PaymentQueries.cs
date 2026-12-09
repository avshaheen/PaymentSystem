using Microsoft.EntityFrameworkCore;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.DataAccess.Queries;

public class PaymentQueries : IPaymentQueries
{
    private readonly PaymentDbContext dbContext;

    public PaymentQueries(PaymentDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<PaymentDetailVM?> GetPaymentAsync(
        long paymentId,
        long userId,
        bool canViewAllPayments,
        CancellationToken cancellationToken = default)
    {
        // The ownership check is part of the WHERE, so another user's payment is never loaded.
        var payment = await dbContext.Payments
            .AsNoTracking()
            .Where(x => x.Id == paymentId && (canViewAllPayments || x.UserId == userId))
            .Join(dbContext.PaymentProviders,
                p => p.ProviderId,
                provider => provider.Id,
                (p, provider) => new PaymentDetailVM
                {
                    Id = p.Id,
                    UserId = p.UserId,
                    ProviderId = p.ProviderId,
                    ProviderName = provider.Name,
                    Amount = p.Money.Amount,
                    Currency = p.Money.Currency,
                    Status = p.Status,
                    AttemptCount = p.AttemptCount,
                    NextRetryAt = p.NextRetryAt,
                    ProviderReference = p.ProviderReference,
                    FailureReason = p.FailureReason,
                    CreationTime = p.CreationTime,
                    UpdateTime = p.UpdateTime
                })
            .FirstOrDefaultAsync(cancellationToken);

        if (payment is null)
            return null;

        payment.History = await dbContext.PaymentStatusHistory
            .AsNoTracking()
            .Where(x => x.PaymentId == paymentId)
            .OrderBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .Select(x => new PaymentStatusHistoryVM
            {
                FromStatus = x.FromStatus,
                ToStatus = x.ToStatus,
                Reason = x.Reason,
                ChangedByUserId = x.ChangedByUserId,
                CreationTime = x.CreationTime
            })
            .ToListAsync(cancellationToken);

        return payment;
    }

    public async Task<PagedList<PaymentVM>> GetPaymentsAsync(
        long userId,
        bool canViewAllPayments,
        PaymentStatus? status,
        Paging paging,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Payments.AsNoTracking();

        if (!canViewAllPayments)
            query = query.Where(x => x.UserId == userId);
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .ThenByDescending(x => x.Id)
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Join(dbContext.PaymentProviders,
                p => p.ProviderId,
                provider => provider.Id,
                (p, provider) => new PaymentVM
                {
                    Id = p.Id,
                    UserId = p.UserId,
                    ProviderId = p.ProviderId,
                    ProviderName = provider.Name,
                    Amount = p.Money.Amount,
                    Currency = p.Money.Currency,
                    Status = p.Status,
                    AttemptCount = p.AttemptCount,
                    NextRetryAt = p.NextRetryAt,
                    ProviderReference = p.ProviderReference,
                    FailureReason = p.FailureReason,
                    CreationTime = p.CreationTime,
                    UpdateTime = p.UpdateTime
                })
            .ToListAsync(cancellationToken);

        return new PagedList<PaymentVM>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = totalCount
        };
    }

    public Task<List<DailyPaymentReportVM>> GetDailyPaymentReportAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
        => dbContext.Database
            .SqlQuery<DailyPaymentReportVM>($"EXEC dbo.usp_GetDailyPaymentReport @From = {from}, @To = {to}")
            .ToListAsync(cancellationToken);
}
