using AutoMapper;
using ECommerce.Domain.Entities.Products;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Catalog;

public sealed class PictureUrlResolver(IOptions<CatalogImageOptions> options) : IValueResolver<Product, ProductDto, string>
{
    public string Resolve(Product source, ProductDto destination, string destinationMember, ResolutionContext context)
    {
        var relativePath = source.PictureUrl;
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(relativePath, UriKind.Absolute, out var absoluteUri))
        {
            return absoluteUri.ToString();
        }

        var baseUrl = options.Value.PublicBaseUrl.TrimEnd('/');
        return $"{baseUrl}/{relativePath.TrimStart('/').Replace('\\', '/')}";
    }
}
