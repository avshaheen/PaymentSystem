namespace PaymentSystem.Application.Interfaces;

public interface IPaymentQueue
{
    ValueTask EnqueueAsync(long paymentId, CancellationToken cancellationToken = default);
}
