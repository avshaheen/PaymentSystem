using PaymentSystem.Application.Interfaces;
using System.Threading.Channels;

namespace PaymentSystem.Infrastructure.Queues;

// In-memory queue for the worker. The database (Status = Pending) is the source of truth,
// so after a restart the pending payments are simply queued again.
public class PaymentChannel : IPaymentQueue
{
    private readonly Channel<long> channel = Channel.CreateUnbounded<long>();

    public ChannelReader<long> Reader => channel.Reader;

    public ValueTask EnqueueAsync(long paymentId, CancellationToken cancellationToken = default)
        => channel.Writer.WriteAsync(paymentId, cancellationToken);
}
