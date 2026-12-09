using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace PaymentSystem.Api.Extensions;

public static class HttpContextExtensions
{
    // Used by the JWT events, which run outside MVC, to still answer with ProblemDetails.
    public static async Task WriteProblemAsync(this HttpContext context, int statusCode, string title, string detail)
    {
        var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateProblemDetails(context, statusCode: statusCode, title: title, detail: detail);

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
