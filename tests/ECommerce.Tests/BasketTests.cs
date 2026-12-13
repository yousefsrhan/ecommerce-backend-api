using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using ECommerce.API.Controllers;
using ECommerce.Application.Baskets;
using ECommerce.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Builder;

namespace ECommerce.Tests;

public sealed class BasketTests
{
    [Fact]
    public void Redis_serializer_round_trips_basket_contents_without_an_owner_key()
    {
        var basket = new BasketContentsDto
        {
            Items = [new BasketItemDto(42, "Shirt", "/shirt.jpg", 12.50m, 2)]
        };

        var json = BasketJsonSerializer.Serialize(basket);
        var restored = BasketJsonSerializer.Deserialize(json);

        Assert.Contains("\"items\"", json);
        Assert.DoesNotContain("owner", json, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(restored);
        Assert.Equal(basket.Items, restored.Items);
    }

    [Fact]
    public async Task Missing_get_returns_empty_without_persisting_and_put_refreshes_ttl()
    {
        var repository = new FakeBasketRepository();
        var service = new BasketService(repository, new BasketOptions { TimeToLiveDays = 3 });

        var missing = await service.GetAsync("user-1");
        Assert.Empty(missing.Items);
        Assert.Empty(repository.Values);

        var saved = await service.PutAsync("user-1", new BasketContentsDto
        {
            Items = [new BasketItemDto(1, "Item", "image", 4m, 1)]
        });

        Assert.Single(saved.Items);
        Assert.Equal(TimeSpan.FromDays(3), repository.LastTimeToLive);
        Assert.Equal(saved.Items, (await service.GetAsync("user-1")).Items);
    }

    [Fact]
    public async Task Basket_operations_are_isolated_by_owner_and_delete_is_idempotent()
    {
        var repository = new FakeBasketRepository();
        var service = new BasketService(repository, new BasketOptions());
        var firstBasket = new BasketContentsDto { Items = [new BasketItemDto(1, "A", "a", 1m, 1)] };
        var secondBasket = new BasketContentsDto { Items = [new BasketItemDto(2, "B", "b", 2m, 1)] };

        await service.PutAsync("user-1", firstBasket);
        await service.PutAsync("user-2", secondBasket);
        Assert.Equal(firstBasket.Items, (await service.GetAsync("user-1")).Items);
        Assert.Equal(secondBasket.Items, (await service.GetAsync("user-2")).Items);

        await service.DeleteAsync("user-1");
        await service.DeleteAsync("user-1");

        Assert.Empty((await service.GetAsync("user-1")).Items);
        Assert.Equal(secondBasket.Items, (await service.GetAsync("user-2")).Items);
    }

    [Fact]
    public async Task Basket_api_requires_identity_and_uses_only_authenticated_subject()
    {
        using var host = await CreateHostAsync();
        using var client = host.GetTestClient();
        var service = host.Services.GetRequiredService<FakeBasketService>();

        var anonymous = await client.GetAsync("/api/baskets");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.Add("X-Test-Subject", "user-one");
        var missing = await client.GetAsync("/api/baskets");
        Assert.Equal(HttpStatusCode.OK, missing.StatusCode);
        Assert.Equal("user-one", service.LastOwnerId);
        Assert.Equal("{\"items\":[]}", await missing.Content.ReadAsStringAsync());

        var rejectedOwnerInput = await client.PutAsJsonAsync("/api/baskets", new
        {
            ownerId = "user-two",
            items = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, rejectedOwnerInput.StatusCode);
        Assert.Equal("user-one", service.LastOwnerId);
        var rejectedMissingItems = await client.PutAsJsonAsync("/api/baskets", new { });
        Assert.Equal(HttpStatusCode.BadRequest, rejectedMissingItems.StatusCode);

        var saved = await client.PutAsJsonAsync("/api/baskets", new
        {
            items = new[] { new { id = 3, productName = "Hat", pictureUrl = "hat", price = 5m, quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal("user-one", service.LastOwnerId);
        Assert.Equal(TimeSpan.FromDays(7), service.LastTtl);

        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", "user-two");
        var otherUserBasket = await client.GetAsync("/api/baskets");
        Assert.Equal(HttpStatusCode.OK, otherUserBasket.StatusCode);
        Assert.Equal("{\"items\":[]}", await otherUserBasket.Content.ReadAsStringAsync());
        Assert.Equal("user-two", service.LastOwnerId);

        client.DefaultRequestHeaders.Remove("X-Test-Subject");
        client.DefaultRequestHeaders.Add("X-Test-Subject", "user-one");
        var originalOwnerBasket = await client.GetAsync("/api/baskets");
        Assert.Equal(HttpStatusCode.OK, originalOwnerBasket.StatusCode);
        Assert.Equal("user-one", service.LastOwnerId);
        Assert.Single((await originalOwnerBasket.Content.ReadFromJsonAsync<BasketContentsDto>())!.Items);

        var deleted = await client.DeleteAsync("/api/baskets");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal("user-one", service.LastOwnerId);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/baskets")).StatusCode);
    }

    private static async Task<IHost> CreateHostAsync() => await Host.CreateDefaultBuilder()
        .ConfigureWebHost(web => web
            .UseTestServer()
            .ConfigureServices(services =>
            {
                services.AddSingleton<FakeBasketService>();
                services.AddSingleton<IBasketService>(provider => provider.GetRequiredService<FakeBasketService>());
                services.AddAuthentication("Test")
                    .AddScheme<AuthenticationSchemeOptions, TestSubjectAuthenticationHandler>("Test", _ => { });
                services.AddAuthorization();
                services.AddControllers().AddApplicationPart(typeof(BasketsController).Assembly);
            })
            .Configure(app =>
            {
                app.UseRouting();
                app.UseAuthentication();
                app.UseAuthorization();
                app.UseEndpoints(endpoints => endpoints.MapControllers());
            }))
        .StartAsync();

    private sealed class FakeBasketRepository : IBasketRepository
    {
        public Dictionary<string, BasketContentsDto> Values { get; } = new();
        public TimeSpan? LastTimeToLive { get; private set; }

        public Task<BasketContentsDto?> GetAsync(string ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Values.GetValueOrDefault(ownerId));

        public Task SetAsync(string ownerId, BasketContentsDto contents, TimeSpan timeToLive, CancellationToken cancellationToken = default)
        {
            Values[ownerId] = contents;
            LastTimeToLive = timeToLive;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            Values.Remove(ownerId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeBasketService : IBasketService
    {
        private readonly Dictionary<string, BasketContentsDto> _values = new();
        public string? LastOwnerId { get; private set; }
        public TimeSpan? LastTtl { get; private set; }

        public Task<BasketContentsDto> GetAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            LastOwnerId = ownerId;
            return Task.FromResult(_values.GetValueOrDefault(ownerId) ?? BasketContentsDto.Empty);
        }

        public Task<BasketContentsDto> PutAsync(string ownerId, BasketContentsDto contents, CancellationToken cancellationToken = default)
        {
            LastOwnerId = ownerId;
            LastTtl = TimeSpan.FromDays(7);
            _values[ownerId] = contents;
            return Task.FromResult(contents);
        }

        public Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            LastOwnerId = ownerId;
            _values.Remove(ownerId);
            return Task.CompletedTask;
        }
    }

    private sealed class TestSubjectAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var subject = Request.Headers["X-Test-Subject"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(subject)) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, subject)], Scheme.Name);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
