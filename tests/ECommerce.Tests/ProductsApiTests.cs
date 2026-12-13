using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Catalog;
using ECommerce.API.Controllers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ECommerce.Tests;

public sealed class ProductsApiTests
{
    [Fact]
    public async Task Catalog_response_filter_reuses_a_variant_and_separates_query_variants()
    {
        using var host = await CreateHostAsync();
        using var client = host.GetTestClient();
        var service = host.Services.GetRequiredService<FakeCatalogService>();

        var first = await client.GetStringAsync("/api/products?brandId=1");
        var repeated = await client.GetStringAsync("/api/products?brandId=1");
        var differentVariant = await client.GetStringAsync("/api/products?brandId=2");

        Assert.Equal(first, repeated);
        Assert.NotEqual(first, differentVariant);
        Assert.Equal(2, service.ListCalls);

        var missingOne = await client.GetAsync("/api/products/999");
        var missingTwo = await client.GetAsync("/api/products/999");
        Assert.Equal(HttpStatusCode.NotFound, missingOne.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingTwo.StatusCode);
        Assert.Equal(2, service.MissingProductCalls);
    }

    [Fact]
    public async Task Catalog_routes_return_successful_data_and_missing_product_returns_not_found()
    {
        using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        var products = await client.GetAsync("/api/products");
        var normalizedProducts = await client.GetAsync("/api/products?pageIndex=-2&pageSize=99&sort=PriceDesc");
        var product = await client.GetAsync("/api/products/1");
        var brands = await client.GetAsync("/api/products/brands");
        var types = await client.GetAsync("/api/products/types");
        var missing = await client.GetAsync("/api/products/999");

        Assert.Equal(HttpStatusCode.OK, products.StatusCode);
        var productPage = await products.Content.ReadFromJsonAsync<PaginatedResult<ProductDto>>();
        Assert.NotNull(productPage);
        Assert.Equal(1, productPage.PageIndex);
        Assert.Equal(ProductQueryParameters.DefaultPageSize, productPage.PageSize);
        Assert.Equal(1, productPage.Count);
        Assert.Equal("Test Item", Assert.Single(productPage.Data).Name);
        var normalizedPage = await normalizedProducts.Content.ReadFromJsonAsync<PaginatedResult<ProductDto>>();
        Assert.NotNull(normalizedPage);
        Assert.Equal(1, normalizedPage.PageIndex);
        Assert.Equal(ProductQueryParameters.MaximumPageSize, normalizedPage.PageSize);
        Assert.Equal(HttpStatusCode.OK, product.StatusCode);
        Assert.Equal(HttpStatusCode.OK, brands.StatusCode);
        Assert.Equal(HttpStatusCode.OK, types.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private static async Task<IHost> CreateHostAsync()
    {
        var host = await Host.CreateDefaultBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddDistributedMemoryCache();
                    services.AddMemoryCache();
                    services.AddScoped<ECommerce.API.Caching.CacheResponseFilter>();
                    services.AddSingleton(new FakeCatalogService());
                    services.AddSingleton<IProductCatalogService>(provider => provider.GetRequiredService<FakeCatalogService>());
                    services.AddControllers().AddApplicationPart(typeof(ProductsController).Assembly);
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapControllers());
                }))
            .StartAsync();
        return host;
    }

    private sealed class FakeCatalogService : IProductCatalogService
    {
        public int ListCalls { get; private set; }
        public int MissingProductCalls { get; private set; }
        private static readonly ProductDto Item = new()
        {
            Id = 1,
            Name = "Test Item",
            Description = "Details",
            PictureUrl = "https://localhost/images/item.jpg",
            Price = 3.5m
        };
        public Task<PaginatedResult<ProductDto>> GetProductsAsync(ProductQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            ListCalls++;
            var item = new ProductDto
            {
                Id = Item.Id,
                Name = parameters.BrandId is null ? "Test Item" : $"Test Item {parameters.BrandId}",
                Description = Item.Description,
                PictureUrl = Item.PictureUrl,
                Price = Item.Price
            };
            return Task.FromResult(new PaginatedResult<ProductDto>(parameters.PageIndex, parameters.PageSize, 1, [item]));
        }
        public Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            MissingProductCalls++;
            return Task.FromResult(id == Item.Id ? Item : null);
        }
        public Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BrandDto>>([new(1, "Brand")]);
        public Task<IReadOnlyList<TypeDto>> GetTypesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TypeDto>>([new(1, "Type")]);
    }
}
