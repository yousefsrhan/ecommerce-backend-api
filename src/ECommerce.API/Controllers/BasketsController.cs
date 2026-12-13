using System.Security.Claims;
using ECommerce.Application.Baskets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize]
[Route("api/baskets")]
public sealed class BasketsController(IBasketService baskets) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(BasketContentsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<BasketContentsDto>> Get(CancellationToken cancellationToken)
    {
        var ownerId = OwnerId();
        if (ownerId is null) return Unauthorized();
        return Ok(await baskets.GetAsync(ownerId, cancellationToken));
    }

    [HttpPut]
    [ProducesResponseType(typeof(BasketContentsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<BasketContentsDto>> Put(
        [FromBody] BasketContentsDto contents, CancellationToken cancellationToken)
    {
        var ownerId = OwnerId();
        if (ownerId is null) return Unauthorized();
        return Ok(await baskets.PutAsync(ownerId, contents, cancellationToken));
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        var ownerId = OwnerId();
        if (ownerId is null) return Unauthorized();
        await baskets.DeleteAsync(ownerId, cancellationToken);
        return NoContent();
    }

    private string? OwnerId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
