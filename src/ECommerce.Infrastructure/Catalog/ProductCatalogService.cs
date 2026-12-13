using ECommerce.Application.Catalog;
using ECommerce.Domain.Entities.Products;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Catalog;

internal sealed class ProductCatalogService(StoreDbContext context) : IProductCatalogService
{
    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default) =>
        await context.Products
            .AsNoTracking()
            .Include(product => product.ProductBrand)
            .Include(product => product.ProductType)
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

    public Task<Product?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Products
            .AsNoTracking()
            .Include(product => product.ProductBrand)
            .Include(product => product.ProductType)
            .SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProductBrand>> GetBrandsAsync(CancellationToken cancellationToken = default) =>
        await context.ProductBrands
            .AsNoTracking()
            .OrderBy(brand => brand.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProductType>> GetTypesAsync(CancellationToken cancellationToken = default) =>
        await context.ProductTypes
            .AsNoTracking()
            .OrderBy(type => type.Id)
            .ToListAsync(cancellationToken);
}
