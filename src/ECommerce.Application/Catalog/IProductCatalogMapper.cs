using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public interface IProductCatalogMapper
{
    ProductDto Map(Product product);
    BrandDto Map(ProductBrand brand);
    TypeDto Map(ProductType type);
}
