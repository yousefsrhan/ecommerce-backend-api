using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public interface IProductCatalogService
{
    Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductBrand>> GetBrandsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductType>> GetTypesAsync(CancellationToken cancellationToken = default);
}
