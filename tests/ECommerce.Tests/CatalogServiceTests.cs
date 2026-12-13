using AutoMapper;
using ECommerce.Application.Catalog;
using ECommerce.Application.Persistence;
using ECommerce.Domain.Entities.Products;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ECommerce.Tests;

public sealed class CatalogServiceTests
{
    private static readonly Product CatalogProduct = new()
    {
        Id = 7,
        Name = "Canvas Bag",
        Description = "Everyday bag",
        PictureUrl = "images/products/bag.jpg",
        Price = 19.95m,
        ProductBrand = new ProductBrand { Id = 2, Name = "Example Brand" },
        ProductType = new ProductType { Id = 3, Name = "Accessories" }
    };

    [Fact]
    public async Task Product_reads_return_mapped_flat_dtos_and_full_picture_urls()
    {
        var mapper = CreateMapper("https://shop.example.test");
        var repository = new FakeRepository<Product>([CatalogProduct]);
        var service = new ProductCatalogService(new FakeUnitOfWork(repository), new ProductCatalogMapper(mapper));

        var products = await service.GetProductsAsync();
        var product = await service.GetProductByIdAsync(7);

        Assert.NotNull(Assert.Single(products));
        Assert.Equal("https://shop.example.test/images/products/bag.jpg", product!.PictureUrl);
        Assert.Equal("Example Brand", product.ProductBrand);
        Assert.Equal("Accessories", product.ProductType);
        Assert.Equal(19.95m, product.Price);
    }

    [Fact]
    public async Task Brand_and_type_reads_map_to_simple_dtos_and_missing_products_return_null()
    {
        var mapper = CreateMapper("https://shop.example.test/");
        var brands = new FakeRepository<ProductBrand>([new ProductBrand { Id = 2, Name = "Example Brand" }]);
        var types = new FakeRepository<ProductType>([new ProductType { Id = 3, Name = "Accessories" }]);
        var products = new FakeRepository<Product>();
        var service = new ProductCatalogService(new FakeUnitOfWork(products, brands, types), new ProductCatalogMapper(mapper));

        Assert.Equal(new BrandDto(2, "Example Brand"), Assert.Single(await service.GetBrandsAsync()));
        Assert.Equal(new TypeDto(3, "Accessories"), Assert.Single(await service.GetTypesAsync()));
        Assert.Null(await service.GetProductByIdAsync(999));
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

    private static IMapper CreateMapper(string baseUrl) =>
        new MapperConfiguration(configuration => configuration.AddProfile<CatalogMappingProfile>(), NullLoggerFactory.Instance)
            .CreateMapper(serviceCtor => serviceCtor == typeof(PictureUrlResolver)
                ? new PictureUrlResolver(Options.Create(new CatalogImageOptions { PublicBaseUrl = baseUrl }))
                : Activator.CreateInstance(serviceCtor)!);

    private sealed class FakeRepository<TEntity>(IReadOnlyList<TEntity>? items = null) : IGenericRepository<TEntity, int>
        where TEntity : ECommerce.Domain.Entities.BaseEntity<int>
    {
        private readonly IReadOnlyList<TEntity> items = items ?? [];

        public Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(items.FirstOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(items);
        public void Add(TEntity entity) => throw new NotSupportedException();
        public void Update(TEntity entity) => throw new NotSupportedException();
        public void Delete(TEntity entity) => throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork(
        FakeRepository<Product>? products = null,
        FakeRepository<ProductBrand>? brands = null,
        FakeRepository<ProductType>? types = null) : IUnitOfWork
    {
        public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : ECommerce.Domain.Entities.BaseEntity<TKey> where TKey : notnull
        {
            object repository = typeof(TEntity) == typeof(Product) ? products ?? new FakeRepository<Product>()
                : typeof(TEntity) == typeof(ProductBrand) ? brands ?? new FakeRepository<ProductBrand>()
                : types ?? new FakeRepository<ProductType>();
            return (IGenericRepository<TEntity, TKey>)repository;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
