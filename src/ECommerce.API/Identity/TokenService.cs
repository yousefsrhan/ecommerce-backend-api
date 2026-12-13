using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ECommerce.Infrastructure.Identity;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.API.Identity;

public sealed class TokenService(JwtSettings settings) : ITokenService
{
    public string CreateToken(ApplicationUser user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var credentials = new SigningCredentials(settings.GetSigningKey(), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience, claims,
            notBefore: DateTime.UtcNow, expires: DateTime.UtcNow.AddMinutes(settings.ExpirationMinutes), signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
