using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentSystem.Application.Common;
using PaymentSystem.Application.Models.RequestModels;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Application.Services;

namespace PaymentSystem.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly AuthService authService;

    public AuthController(AuthService authService)
    {
        this.authService = authService;
    }

    /// <summary>
    /// Log in and get a JWT. Seeded accounts: admin@test.com / Admin@123, user1@test.com / User1@123, user2@test.com / User2@123
    /// </summary>
    [HttpPost("Login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenVM), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ServiceReply<TokenVM>> Login([FromBody] LoginVM model, CancellationToken cancellationToken)
    {
        var reply = await authService.LoginAsync(model, cancellationToken);

        return reply;
    }
}
