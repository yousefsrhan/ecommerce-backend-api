using AutoMapper;
using ECommerce.Application.Catalog;
using ECommerce.Domain.Entities.Products;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Tests;

public sealed class CatalogMappingRegistrationTests
{
    [Fact]
    public void Mapper_resolves_picture_url_resolver_through_the_container()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<CatalogImageOptions>(options => options.PublicBaseUrl = "https://cdn.example.test/");
        services.AddAutoMapper(configuration => configuration.AddProfile<CatalogMappingProfile>());
        services.AddTransient<PictureUrlResolver>();
        using var provider = services.BuildServiceProvider();

        var mapped = provider.GetRequiredService<IMapper>().Map<ProductDto>(new Product
        {
            Name = "Classic White T-Shirt",
            Description = "desc",
            Price = 12m,
            PictureUrl = "images/products/ClassicWhiteTShirt.jpeg",
            ProductBrand = new ProductBrand { Name = "H&M" },
            ProductType = new ProductType { Name = "T-Shirt" }
        });

        Assert.Equal("https://cdn.example.test/images/products/ClassicWhiteTShirt.jpeg", mapped.PictureUrl);
        Assert.Equal("H&M", mapped.ProductBrand);
        Assert.Equal("T-Shirt", mapped.ProductType);
    }
}
