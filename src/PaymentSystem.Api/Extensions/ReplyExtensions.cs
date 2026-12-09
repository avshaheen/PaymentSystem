using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Application.Common;

namespace PaymentSystem.Api.Extensions;

public static class ReplyExtensions
{
    // Builds a ProblemDetails response with the HTTP status taken from the reply code.
    public static ObjectResult ToProblemResult(this ControllerBase controller, ReplyCode code, string? message)
    {
        var statusCode = code.GetHttpStatusCode();

        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext,
            statusCode: statusCode,
            title: code.ToTitle(),
            detail: message);

        problem.Extensions["code"] = code.GetInternalCode();

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }
}
