using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Api.Extensions;
using PaymentSystem.Application.Authorization;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Application.Services;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService paymentService;

    public PaymentsController(PaymentService paymentService)
    {
        this.paymentService = paymentService;
    }

    /// <summary>
    /// Submit a payment. It's saved as Pending and processed in the background.
    /// Sending the same Idempotency-Key again returns the original payment; the same key with a different body returns 409.
    /// </summary>
    [HttpPost]
    [Authorize(Permissions.PaymentsCreate)]
    [ProducesResponseType(typeof(PaymentVM), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ServiceReply<PaymentVM>> CreatePayment(
        [FromBody] CreatePaymentVM model,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var userId = User.GetCurrentUserId()!.Value;

        var reply = await paymentService.CreatePaymentAsync(userId, model, idempotencyKey, cancellationToken);

        return reply;
    }

    /// <summary>
    /// List payments. Users get their own, admins get all.
    /// </summary>
    [HttpGet]
    [Authorize(Permissions.PaymentsView)]
    [ProducesResponseType(typeof(PagedList<PaymentVM>), StatusCodes.Status200OK)]
    public async Task<ServiceReply<PagedList<PaymentVM>>> GetPayments(
        [FromQuery] PaymentStatus? status,
        [FromQuery] Paging paging,
        CancellationToken cancellationToken)
    {
        var userId = User.GetCurrentUserId()!.Value;
        var isAdmin = User.IsAdmin();

        var reply = await paymentService.GetPaymentsAsync(userId, isAdmin, status, paging, cancellationToken);

        return reply;
    }

    /// <summary>
    /// Get one payment with its status history. Another user's payment returns 404.
    /// </summary>
    [HttpGet("{id:long}")]
    [Authorize(Permissions.PaymentsView)]
    [ProducesResponseType(typeof(PaymentDetailVM), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ServiceReply<PaymentDetailVM>> GetPayment(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetCurrentUserId()!.Value;
        var isAdmin = User.IsAdmin();

        var reply = await paymentService.GetPaymentAsync(id, userId, isAdmin, cancellationToken);

        return reply;
    }

    /// <summary>
    /// Admin only: re-trigger a failed payment.
    /// </summary>
    [HttpPost("{id:long}/Retry")]
    [Authorize(Permissions.PaymentsProcess)]
    [ProducesResponseType(typeof(PaymentVM), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ServiceReply<PaymentVM>> RetryPayment(long id, CancellationToken cancellationToken)
    {
        var adminUserId = User.GetCurrentUserId()!.Value;

        var reply = await paymentService.RetryPaymentAsync(id, adminUserId, cancellationToken);

        return reply;
    }
}
