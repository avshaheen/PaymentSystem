using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Api.Extensions;
using PaymentSystem.Application.Common;
using PaymentSystem.Domain.Common;

namespace PaymentSystem.Api.Controllers;

public class ExceptionController : ControllerBase
{
    private readonly ILogger<ExceptionController> logger;

    public ExceptionController(ILogger<ExceptionController> logger)
    {
        this.logger = logger;
    }

    [Route("/error")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult HandleExceptions()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;

        switch (exception)
        {
            case DomainException:
                return this.ToProblemResult(ReplyCode.ValidationError, exception.Message);

            case ConcurrencyConflictException:
                return this.ToProblemResult(ReplyCode.ConcurrentRequestNotAllowed, "The record was changed by another request. Please try again.");

            default:
                logger.LogError(exception, "Unhandled exception");
                return this.ToProblemResult(ReplyCode.ServerError, "Something went wrong.");
        }
    }
}
