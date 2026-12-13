using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ECommerce.API.Identity;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "ECommerce.API";
    public string Audience { get; set; } = "ECommerce.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;

    public SymmetricSecurityKey GetSigningKey()
    {
        var bytes = Encoding.UTF8.GetBytes(SigningKey);
        if (bytes.Length < 32)
            throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 bytes using a secret store or environment variable.");
        return new SymmetricSecurityKey(bytes);
    }
}
