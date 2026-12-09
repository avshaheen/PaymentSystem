using PaymentSystem.Domain.Enums;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace PaymentSystem.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static long? GetCurrentUserId(this ClaimsPrincipal user)
        => user.FindFirstValue(JwtRegisteredClaimNames.Sub) switch
        {
            null => null,
            { } val => Convert.ToInt64(val)
        };

    // Admins see every payment, users only their own.
    public static bool IsAdmin(this ClaimsPrincipal user)
        => user.IsInRole(nameof(UserRole.Admin));
}
