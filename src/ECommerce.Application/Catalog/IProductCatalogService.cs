namespace ECommerce.Application.Catalog;

public interface IProductCatalogService
{
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TypeDto>> GetTypesAsync(CancellationToken cancellationToken = default);
}
