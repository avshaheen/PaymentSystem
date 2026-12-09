using System.Text.RegularExpressions;

namespace PaymentSystem.Application.Common;

public static class ReplyCodeExtensions
{
    public static int GetHttpStatusCode(this ReplyCode code) => (int)code % 1000;

    public static int GetInternalCode(this ReplyCode code) => (int)code / 1000;

    // PaymentNotFound => "Payment not found"
    public static string ToTitle(this ReplyCode code)
    {
        var words = Regex.Replace(code.ToString(), "(?<!^)([A-Z])", " $1").ToLowerInvariant();
        return char.ToUpperInvariant(words[0]) + words[1..];
    }
}
