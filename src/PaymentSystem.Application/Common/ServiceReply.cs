namespace PaymentSystem.Application.Common;

// Lets the API filter read any ServiceReply<T> without knowing T.
public interface IServiceReply
{
    ReplyCode Code { get; }
    object? Value { get; }
    string? Message { get; }
    bool IsSuccess { get; }
}

public class ServiceReply<T> : IServiceReply
{
    private ServiceReply(ReplyCode code, T? result, string? message)
    {
        Code = code;
        Result = result;
        Message = message;
    }

    public ReplyCode Code { get; }
    public T? Result { get; }
    public string? Message { get; }
    public bool IsSuccess => Code.GetHttpStatusCode() < 400;

    object? IServiceReply.Value => Result;

    public static ServiceReply<T> Success(T result, ReplyCode code = ReplyCode.Ok)
        => new(code, result, null);

    public static ServiceReply<T> Failure(ReplyCode code, string? message = null)
        => new(code, default, message);
}
