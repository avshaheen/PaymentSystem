using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PaymentSystem.Application.Authorization;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Application.Services;

namespace PaymentSystem.Api.Admin;

[Route("api/admin/[controller]")]
[ApiController]
[Authorize(Policies.AdminOnly)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class ReportsController : ControllerBase
{
    private readonly ReportService reportService;

    public ReportsController(ReportService reportService)
    {
        this.reportService = reportService;
    }

    /// <summary>
    /// Daily payment count and total amount per provider and status. Dates are UTC, both inclusive.
    /// </summary>
    [HttpGet("DailyPayments")]
    [ProducesResponseType(typeof(List<DailyPaymentReportVM>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ServiceReply<List<DailyPaymentReportVM>>> GetDailyPaymentReport(
        [FromQuery, BindRequired] DateOnly from,
        [FromQuery, BindRequired] DateOnly to,
        CancellationToken cancellationToken)
    {
        var reply = await reportService.GetDailyPaymentReportAsync(from, to, cancellationToken);

        return reply;
    }
}
