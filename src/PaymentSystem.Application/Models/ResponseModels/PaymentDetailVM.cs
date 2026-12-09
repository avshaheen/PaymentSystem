using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Application.Models.ResponseModels;

public class PaymentDetailVM : PaymentVM
{
    public List<PaymentStatusHistoryVM> History { get; set; } = new();
}

public class PaymentStatusHistoryVM
{
    public PaymentStatus? FromStatus { get; set; }
    public PaymentStatus ToStatus { get; set; }
    public string? Reason { get; set; }

    // null = changed by the system
    public long? ChangedByUserId { get; set; }

    public DateTimeOffset CreationTime { get; set; }
}
