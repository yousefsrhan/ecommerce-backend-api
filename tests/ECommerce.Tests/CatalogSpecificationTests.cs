using AutoMapper;
using ECommerce.Application.Catalog;
using ECommerce.Domain.Entities.Products;
using ECommerce.Infrastructure.Data;
using ECommerce.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests;

public sealed class CatalogSpecificationTests
{
    [Fact]
    public async Task Filters_search_and_related_data_are_applied_to_product_reads()
    {
        await using var database = await CatalogDatabase.CreateAsync();

        var brandFiltered = await database.ReadAsync(new ProductQueryParameters { BrandId = 1, PageSize = 10 });
        var typeFiltered = await database.ReadAsync(new ProductQueryParameters { TypeId = 2, PageSize = 10 });
        var searched = await database.ReadAsync(new ProductQueryParameters { SearchValue = "sHiRt", PageSize = 10 });
        var combined = await database.ReadAsync(new ProductQueryParameters
        {
            BrandId = 1,
            TypeId = 1,
            SearchValue = " red ",
            PageSize = 10
        });

        Assert.Equal([1, 3, 5], brandFiltered.Data.Select(product => product.Id));
        Assert.Equal(3, brandFiltered.Count);
        Assert.Equal([3, 6], typeFiltered.Data.Select(product => product.Id));
        Assert.Equal(2, typeFiltered.Count);
        Assert.Equal([1, 2, 6], searched.Data.Select(product => product.Id));
        Assert.Equal(3, searched.Count);
        Assert.Equal([1], combined.Data.Select(product => product.Id));
        Assert.Equal(1, combined.Count);
        Assert.Equal("H&M", combined.Data[0].ProductBrand);
        Assert.Equal("Tops", combined.Data[0].ProductType);
    }

    [Theory]
    [InlineData(ProductSortOption.NameAsc, new[] { 6, 5, 2, 3, 1, 4 })]
    [InlineData(ProductSortOption.NameDesc, new[] { 4, 1, 3, 2, 5, 6 })]
    [InlineData(ProductSortOption.PriceAsc, new[] { 2, 5, 6, 1, 3, 4 })]
    [InlineData(ProductSortOption.PriceDesc, new[] { 4, 3, 1, 6, 2, 5 })]
    [InlineData(ProductSortOption.None, new[] { 1, 2, 3, 4, 5, 6 })]
    public async Task Each_sort_option_has_stable_order(ProductSortOption sort, int[] expectedIds)
    {
        await using var database = await CatalogDatabase.CreateAsync();

        var result = await database.ReadAsync(new ProductQueryParameters { Sort = sort, PageSize = 10 });

        Assert.Equal(expectedIds, result.Data.Select(product => product.Id));
    }

    [Fact]
    public async Task Count_uses_filters_before_paging_and_pages_report_their_slice()
    {
        await using var database = await CatalogDatabase.CreateAsync();

        var first = await database.ReadAsync(new ProductQueryParameters { PageIndex = 1, PageSize = 2 });
        var filtered = await database.ReadAsync(new ProductQueryParameters { SearchValue = "shirt", PageIndex = 1, PageSize = 2 });
        var last = await database.ReadAsync(new ProductQueryParameters { PageIndex = 3, PageSize = 2 });
        var empty = await database.ReadAsync(new ProductQueryParameters { PageIndex = 4, PageSize = 2 });

        Assert.Equal(6, first.Count);
        Assert.Equal(1, first.PageIndex);
        Assert.Equal(2, first.PageSize);
        Assert.Equal([1, 2], first.Data.Select(product => product.Id));
        Assert.Equal(3, filtered.Count);
        Assert.Equal([1, 2], filtered.Data.Select(product => product.Id));
        Assert.Equal(6, last.Count);
        Assert.Equal([5, 6], last.Data.Select(product => product.Id));
        Assert.Equal(6, empty.Count);
        Assert.Empty(empty.Data);
    }

    [Fact]
    public async Task Detail_query_includes_brand_and_type_and_not_found_remains_null()
    {
        await using var database = await CatalogDatabase.CreateAsync();

        var product = await database.Service.GetProductByIdAsync(1);
        var missing = await database.Service.GetProductByIdAsync(999);

        Assert.NotNull(product);
        Assert.Equal("H&M", product.ProductBrand);
        Assert.Equal("Tops", product.ProductType);
        Assert.Null(missing);
    }

    [Fact]
    public async Task Invalid_page_index_is_normalized_and_page_size_uses_default_and_cap()
    {
        await using var database = await CatalogDatabase.CreateAsync();

        var zeroIndex = await database.ReadAsync(new ProductQueryParameters { PageIndex = 0, PageSize = 100 });
        var negativeIndex = await database.ReadAsync(new ProductQueryParameters { PageIndex = -3, PageSize = 0 });
        var distantPage = await database.ReadAsync(new ProductQueryParameters { PageIndex = int.MaxValue, PageSize = 10 });

        Assert.Equal(1, zeroIndex.PageIndex);
        Assert.Equal(ProductQueryParameters.MaximumPageSize, zeroIndex.PageSize);
        Assert.Equal(6, zeroIndex.Data.Count);
        Assert.Equal(1, negativeIndex.PageIndex);
        Assert.Equal(ProductQueryParameters.DefaultPageSize, negativeIndex.PageSize);
        Assert.Equal(5, negativeIndex.Data.Count);
        Assert.Equal(int.MaxValue, distantPage.PageIndex);
        Assert.Empty(distantPage.Data);
    }

    private sealed class CatalogDatabase(StoreDbContext context, ProductCatalogService service) : IAsyncDisposable
    {
        public ProductCatalogService Service { get; } = service;

        public static async Task<CatalogDatabase> CreateAsync()
        {
            var context = new StoreDbContext(new DbContextOptionsBuilder<StoreDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            await context.Database.EnsureCreatedAsync();
            context.ProductBrands.AddRange(
                new ProductBrand { Id = 1, Name = "H&M" },
                new ProductBrand { Id = 2, Name = "ZARA" });
            context.ProductTypes.AddRange(
                new ProductType { Id = 1, Name = "Tops" },
                new ProductType { Id = 2, Name = "Bottoms" },
                new ProductType { Id = 3, Name = "Outerwear" });
            context.Products.AddRange(
                Product(1, "Red Shirt", 20, 1, 1),
                Product(2, "Blue Shirt", 10, 2, 1),
                Product(3, "Green Pants", 30, 1, 2),
                Product(4, "Red Shoes", 40, 2, 3),
                Product(5, "Blue Jacket", 10, 1, 3),
                Product(6, "Black Shirt", 15, 2, 2));
            await context.SaveChangesAsync();

            var mapper = CatalogServiceTests.CreateMapper("https://shop.example.test");
            var service = new ProductCatalogService(new UnitOfWork(context), new ProductCatalogMapper(mapper));
            return new CatalogDatabase(context, service);
        }

        public Task<PaginatedResult<ProductDto>> ReadAsync(ProductQueryParameters parameters) => Service.GetProductsAsync(parameters);

        public async ValueTask DisposeAsync()
        {
            await context.DisposeAsync();
        }

        private static Product Product(int id, string name, decimal price, int brandId, int typeId) => new()
        {
            Id = id,
            Name = name,
            Description = $"Description for {name}",
            PictureUrl = $"images/products/{id}.jpg",
            Price = price,
            BrandId = brandId,
            TypeId = typeId
        };
    }
}
