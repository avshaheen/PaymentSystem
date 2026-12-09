using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Domain.Entities;

// Audit row, part of the Payment aggregate. Only Payment creates these.
public class PaymentStatusHistory : BaseEntity<long>
{
    // for EF Core
    private PaymentStatusHistory() { }

    internal PaymentStatusHistory(PaymentStatus? fromStatus, PaymentStatus toStatus, string? reason, long? changedByUserId)
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Reason = reason;
        ChangedByUserId = changedByUserId;
    }

    public long PaymentId { get; private set; }
    public PaymentStatus? FromStatus { get; private set; }
    public PaymentStatus ToStatus { get; private set; }
    public string? Reason { get; private set; }

    // null means the change was made by a background job
    public long? ChangedByUserId { get; private set; }
}
