using ECommerce.Application.Catalog;
using ECommerce.Domain.Entities.Products;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductCatalogService catalog) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Product>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Product>>> GetProducts(CancellationToken cancellationToken) =>
        Ok(await catalog.GetProductsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Product>> GetProduct(int id, CancellationToken cancellationToken)
    {
        var product = await catalog.GetProductByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("brands")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductBrand>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductBrand>>> GetBrands(CancellationToken cancellationToken) =>
        Ok(await catalog.GetBrandsAsync(cancellationToken));

    [HttpGet("types")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductType>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductType>>> GetTypes(CancellationToken cancellationToken) =>
        Ok(await catalog.GetTypesAsync(cancellationToken));
}
