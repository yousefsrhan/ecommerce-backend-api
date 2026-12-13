using AutoMapper;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public sealed class ProductCatalogMapper(IMapper mapper) : IProductCatalogMapper
{
    public ProductDto Map(Product product) => mapper.Map<ProductDto>(product);
    public BrandDto Map(ProductBrand brand) => mapper.Map<BrandDto>(brand);
    public TypeDto Map(ProductType type) => mapper.Map<TypeDto>(type);
}
