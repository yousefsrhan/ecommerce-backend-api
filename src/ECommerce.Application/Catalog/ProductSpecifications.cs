using ECommerce.Application.Specifications;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public sealed class ProductCatalogSpecification : BaseSpecification<Product>
{
    public ProductCatalogSpecification(ProductQueryParameters parameters)
        : base(BuildCriteria(parameters))
    {
        AddInclude(product => product.ProductBrand);
        AddInclude(product => product.ProductType);

        switch (parameters.Sort)
        {
            case ProductSortOption.NameAsc:
                ApplyOrderBy(product => product.Name);
                break;
            case ProductSortOption.NameDesc:
                ApplyOrderByDescending(product => product.Name);
                break;
            case ProductSortOption.PriceAsc:
                ApplyOrderBy(product => product.Price);
                break;
            case ProductSortOption.PriceDesc:
                ApplyOrderByDescending(product => product.Price);
                break;
            default:
                ApplyOrderBy(product => product.Id);
                break;
        }

        ApplyThenBy(product => product.Id);
        ApplyPaging(parameters.PageIndex, parameters.PageSize);
    }

    private static System.Linq.Expressions.Expression<Func<Product, bool>> BuildCriteria(ProductQueryParameters parameters)
    {
        var search = parameters.SearchValue?.Trim().ToLowerInvariant();
        return product =>
            (!parameters.BrandId.HasValue || product.BrandId == parameters.BrandId.Value) &&
            (!parameters.TypeId.HasValue || product.TypeId == parameters.TypeId.Value) &&
            (string.IsNullOrEmpty(search) || product.Name.ToLower().Contains(search));
    }
}

public sealed class ProductByIdSpecification : BaseSpecification<Product>
{
    public ProductByIdSpecification(int id) : base(product => product.Id == id)
    {
        AddInclude(product => product.ProductBrand);
        AddInclude(product => product.ProductType);
    }
}

