using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PaymentSystem.Api.Extensions;
using PaymentSystem.Application.Common;

namespace PaymentSystem.Api.Filters;

// Actions just return a ServiceReply. This turns it into the real HTTP response:
// success => the result with the status from the reply code, failure => ProblemDetails.
public class ServiceReplyFilterAttribute : ActionFilterAttribute
{
    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if ((context.Result as ObjectResult)?.Value is not IServiceReply reply)
            return;

        var controller = (ControllerBase)context.Controller;

        context.Result = reply.IsSuccess
            ? new ObjectResult(reply.Value) { StatusCode = reply.Code.GetHttpStatusCode() }
            : controller.ToProblemResult(reply.Code, reply.Message);
    }
}
