using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Application.Authorization;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Application.Services;

namespace PaymentSystem.Api.Admin;

[Route("api/admin/[controller]")]
[ApiController]
[Authorize(Permissions.ProvidersManage)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class ProvidersController : ControllerBase
{
    private readonly ProviderService providerService;

    public ProvidersController(ProviderService providerService)
    {
        this.providerService = providerService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ProviderVM>), StatusCodes.Status200OK)]
    public async Task<ServiceReply<List<ProviderVM>>> GetProviders(CancellationToken cancellationToken)
    {
        var reply = await providerService.GetProvidersAsync(cancellationToken);

        return reply;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProviderVM), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ServiceReply<ProviderVM>> GetProvider(int id, CancellationToken cancellationToken)
    {
        var reply = await providerService.GetProviderAsync(id, cancellationToken);

        return reply;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProviderVM), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ServiceReply<ProviderVM>> CreateProvider([FromBody] CreateProviderVM model, CancellationToken cancellationToken)
    {
        var reply = await providerService.CreateProviderAsync(model, cancellationToken);

        return reply;
    }

    /// <summary>
    /// Update a provider's name, currencies and active flag. Inactive providers can't take new payments.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProviderVM), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ServiceReply<ProviderVM>> UpdateProvider(int id, [FromBody] UpdateProviderVM model, CancellationToken cancellationToken)
    {
        var reply = await providerService.UpdateProviderAsync(id, model, cancellationToken);

        return reply;
    }
}
