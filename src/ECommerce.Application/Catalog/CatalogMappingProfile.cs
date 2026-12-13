using AutoMapper;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Catalog;

public sealed class CatalogMappingProfile : Profile
{
    public CatalogMappingProfile()
    {
        CreateMap<Product, ProductDto>()
            .ForMember(dto => dto.PictureUrl, options => options.MapFrom<PictureUrlResolver>())
            .ForMember(dto => dto.ProductBrand, options => options.MapFrom(product => product.ProductBrand == null ? null : product.ProductBrand.Name))
            .ForMember(dto => dto.ProductType, options => options.MapFrom(product => product.ProductType == null ? null : product.ProductType.Name));
        CreateMap<ProductBrand, BrandDto>();
        CreateMap<ProductType, TypeDto>();
    }
}
