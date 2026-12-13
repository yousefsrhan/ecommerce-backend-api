using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using ECommerce.API.Caching;
using ECommerce.API.Identity;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.Tests;

public sealed class Phase04CacheAndIdentityTests
{
    [Fact]
    public void Cache_key_is_stable_for_query_order_and_isolated_by_path_and_query_values()
    {
        var first = Request("/api/products", "?brandId=1&typeId=2");
        var reordered = Request("/api/products", "?typeId=2&brandId=1");
        var otherFilter = Request("/api/products", "?brandId=2&typeId=2");
        var otherPath = Request("/api/products/1", "?brandId=1&typeId=2");

        Assert.Equal(CacheKeyBuilder.ForRequest(first), CacheKeyBuilder.ForRequest(reordered));
        Assert.NotEqual(CacheKeyBuilder.ForRequest(first), CacheKeyBuilder.ForRequest(otherFilter));
        Assert.NotEqual(CacheKeyBuilder.ForRequest(first), CacheKeyBuilder.ForRequest(otherPath));
    }

    [Fact]
    public void Cache_key_encodes_delimiters_inside_values()
    {
        var encodedDelimiters = Request("/api/products", "?a=x%26b%3Dy");
        var separateParameters = Request("/api/products", "?a=x&b=y");

        Assert.NotEqual(CacheKeyBuilder.ForRequest(encodedDelimiters), CacheKeyBuilder.ForRequest(separateParameters));
    }

    [Fact]
    public void Cache_key_preserves_order_of_repeated_values()
    {
        var forward = Request("/api/products", "?tag=red&tag=blue");
        var reversed = Request("/api/products", "?tag=blue&tag=red");

        Assert.NotEqual(CacheKeyBuilder.ForRequest(forward), CacheKeyBuilder.ForRequest(reversed));
    }

    [Fact]
    public void Token_service_issues_signed_tokens_with_subject_and_validation_boundaries()
    {
        var settings = TestJwtSettings();
        var user = new ApplicationUser { Id = "user-123", Email = "user@example.test" };
        var serialized = new TokenService(settings).CreateToken(user);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(serialized, Validation(settings), out _);

        Assert.Equal(user.Id, principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value);
        Assert.Throws<SecurityTokenInvalidAudienceException>(() => handler.ValidateToken(serialized,
            Validation(settings, audience: "different-client"), out _));
    }

    [Fact]
    public async Task Identity_routes_require_validated_token_and_bind_address_to_claimed_user()
    {
        await using var factory = new IdentityApiFactory();
        using var client = factory.CreateClient();

        var anonymous = await client.GetAsync("/api/auth/currentuser");
        Assert.True(anonymous.StatusCode == HttpStatusCode.Unauthorized, $"Anonymous response was {(int)anonymous.StatusCode}: {await anonymous.Content.ReadAsStringAsync()}");

        var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "phase04@example.test",
            password = "SafePass123"
        });
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        var result = await registration.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));

        var emailExists = await client.GetFromJsonAsync<bool>("/api/auth/emailexists?email=phase04%40example.test");
        Assert.True(emailExists);
        var badLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "phase04@example.test", password = "WrongPassword123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "phase04@example.test", password = "SafePass123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        var currentUser = await client.GetAsync("/api/auth/currentuser");
        Assert.Equal(HttpStatusCode.OK, currentUser.StatusCode);
        var update = await client.PutAsJsonAsync("/api/auth/address", new
        {
            addressLine = "10 Main St", city = "Cairo", state = "Cairo", zipCode = "11511"
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var address = await client.GetFromJsonAsync<AddressPayload>("/api/auth/address");
        Assert.Equal("10 Main St", address?.AddressLine);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token + "x");
        var tamperedToken = await client.GetAsync("/api/auth/currentuser");
        Assert.Equal(HttpStatusCode.Unauthorized, tamperedToken.StatusCode);
    }

    private static Microsoft.AspNetCore.Http.HttpRequest Request(string path, string query)
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Request.Path = path;
        context.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString(query);
        return context.Request;
    }

    private static JwtSettings TestJwtSettings() => new()
    {
        Issuer = "ECommerce.Tests",
        Audience = "ECommerce.Tests.Client",
        SigningKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))
    };

    private static TokenValidationParameters Validation(JwtSettings settings, string? audience = null) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = settings.Issuer,
        ValidateAudience = true,
        ValidAudience = audience ?? settings.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = settings.GetSigningKey(),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    private sealed record AuthPayload(string Token);
    private sealed record AddressPayload(string? AddressLine, string? City, string? State, string? ZipCode);

    private sealed class IdentityApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _signingKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        private readonly string _databaseName = $"phase04-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.UseSetting("Jwt:Issuer", "ECommerce.Tests");
            builder.UseSetting("Jwt:Audience", "ECommerce.Tests.Client");
            builder.UseSetting("Jwt:SigningKey", _signingKey);
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ECommerce.Tests",
                ["Jwt:Audience"] = "ECommerce.Tests.Client",
                ["Jwt:SigningKey"] = _signingKey,
                ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused"
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IdentityDbContext>();
                services.RemoveAll<DbContextOptions<IdentityDbContext>>();
                services.AddDbContext<IdentityDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            });
        }
    }
}
