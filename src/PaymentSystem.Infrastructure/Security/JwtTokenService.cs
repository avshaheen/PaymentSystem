using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PaymentSystem.Application.Authorization;
using PaymentSystem.Application.Configurations;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.ResponseModels;
using PaymentSystem.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PaymentSystem.Infrastructure.Security;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtConfigs jwtConfigs;

    public JwtTokenService(IOptions<JwtConfigs> jwtConfigs)
    {
        this.jwtConfigs = jwtConfigs.Value;
    }

    public TokenVM GenerateToken(User user)
    {
        var permissions = RolePermissions.GetPermissions(user.Role);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(jwtConfigs.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(CustomClaimTypes.Role, user.Role.ToString())
        };
        claims.AddRange(permissions.Select(permission => new Claim(CustomClaimTypes.Permission, permission)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfigs.Secret));
        var token = new JwtSecurityToken(
            issuer: jwtConfigs.Issuer,
            audience: jwtConfigs.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new TokenVM
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt,
            Role = user.Role.ToString(),
            Permissions = permissions.ToList()
        };
    }
}
