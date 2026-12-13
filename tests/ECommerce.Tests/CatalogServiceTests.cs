using AutoMapper;
using ECommerce.Application.Catalog;
using ECommerce.Domain.Entities.Products;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ECommerce.Tests;

public sealed class CatalogServiceTests
{
    [Fact]
    public void Product_mapping_preserves_related_names_and_resolves_picture_urls()
    {
        var mapper = CreateMapper("https://shop.example.test");
        var product = new Product
        {
            Id = 7,
            Name = "Canvas Bag",
            PictureUrl = "images/products/bag.jpg",
            ProductBrand = new ProductBrand { Id = 2, Name = "Example Brand" },
            ProductType = new ProductType { Id = 3, Name = "Accessories" }
        };

        var dto = mapper.Map<ProductDto>(product);

        Assert.Equal("Example Brand", dto.ProductBrand);
        Assert.Equal("Accessories", dto.ProductType);
        Assert.Equal("https://shop.example.test/images/products/bag.jpg", dto.PictureUrl);
    }

    [Fact]
    public void Picture_url_mapping_preserves_absolute_urls_and_handles_empty_paths()
    {
        var mapper = CreateMapper("https://shop.example.test/");
        var absolute = new Product { Id = 7, Name = "Canvas Bag", PictureUrl = "https://cdn.example.test/products/bag.jpg" };
        var empty = new Product { Id = 8, Name = "No image", PictureUrl = " " };

        Assert.Equal("https://cdn.example.test/products/bag.jpg", mapper.Map<ProductDto>(absolute).PictureUrl);
        Assert.Equal(string.Empty, mapper.Map<ProductDto>(empty).PictureUrl);
    }

    internal static IMapper CreateMapper(string baseUrl) =>
        new MapperConfiguration(configuration => configuration.AddProfile<CatalogMappingProfile>(), NullLoggerFactory.Instance)
            .CreateMapper(serviceCtor => serviceCtor == typeof(PictureUrlResolver)
                ? new PictureUrlResolver(Options.Create(new CatalogImageOptions { PublicBaseUrl = baseUrl }))
                : Activator.CreateInstance(serviceCtor)!);
}
