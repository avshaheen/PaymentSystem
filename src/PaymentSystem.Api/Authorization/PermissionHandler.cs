using Microsoft.AspNetCore.Authorization;
using PaymentSystem.Application.Authorization;

namespace PaymentSystem.Api.Authorization;

// Passes when the token carries the required "permission" claim.
public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.HasClaim(CustomClaimTypes.Permission, requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
