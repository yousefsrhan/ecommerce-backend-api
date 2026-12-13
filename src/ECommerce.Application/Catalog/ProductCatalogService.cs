using ECommerce.Application.Persistence;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public sealed class ProductCatalogService(IUnitOfWork unitOfWork, IProductCatalogMapper mapper) : IProductCatalogService
{
    public async Task<PaginatedResult<ProductDto>> GetProductsAsync(ProductQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var repository = unitOfWork.GetRepository<Product, int>();
        var specification = new ProductCatalogSpecification(parameters);
        var products = await repository.GetAllAsync(specification, cancellationToken);
        var count = await repository.CountAsync(specification, cancellationToken);
        return new PaginatedResult<ProductDto>(parameters.PageIndex, parameters.PageSize, count, products.Select(mapper.Map).ToArray());
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await unitOfWork.GetRepository<Product, int>().GetByIdAsync(new ProductByIdSpecification(id), cancellationToken);
        return product is null ? null : mapper.Map(product);
    }

    public async Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default)
    {
        var brands = await unitOfWork.GetRepository<ProductBrand, int>().GetAllAsync(cancellationToken);
        return brands.Select(mapper.Map).ToArray();
    }

    public async Task<IReadOnlyList<TypeDto>> GetTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await unitOfWork.GetRepository<ProductType, int>().GetAllAsync(cancellationToken);
        return types.Select(mapper.Map).ToArray();
    }
}
