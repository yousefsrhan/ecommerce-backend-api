using ECommerce.Application.Catalog;
using Microsoft.AspNetCore.Mvc;
using ECommerce.API.Caching;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductCatalogService catalog) : ControllerBase
{
    [HttpGet]
    [CacheResponse]
    [ProducesResponseType(typeof(PaginatedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<ProductDto>>> GetProducts(
        [FromQuery] ProductQueryParameters parameters,
        CancellationToken cancellationToken) =>
        Ok(await catalog.GetProductsAsync(parameters, cancellationToken));

    [HttpGet("{id:int}")]
    [CacheResponse]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetProduct(int id, CancellationToken cancellationToken)
    {
        var product = await catalog.GetProductByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("brands")]
    [CacheResponse]
    [ProducesResponseType(typeof(IReadOnlyList<BrandDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BrandDto>>> GetBrands(CancellationToken cancellationToken) =>
        Ok(await catalog.GetBrandsAsync(cancellationToken));

    [HttpGet("types")]
    [CacheResponse]
    [ProducesResponseType(typeof(IReadOnlyList<TypeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TypeDto>>> GetTypes(CancellationToken cancellationToken) =>
        Ok(await catalog.GetTypesAsync(cancellationToken));
}
