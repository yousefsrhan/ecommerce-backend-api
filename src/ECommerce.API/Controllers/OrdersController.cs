using System.Security.Claims;
using ECommerce.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orders) : ControllerBase
{
    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetIdentity(out var ownerId, out var email)) return Unauthorized();
        var result = await orders.CreateAsync(ownerId, email, request, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Error!.Kind == OrderErrorKind.Persistence) return Problem(result.Error.Message);
            return BadRequest(new ProblemDetails { Title = result.Error.Message });
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetIdentity(out _, out var email)) return Unauthorized();
        return Ok(await orders.GetForBuyerAsync(email, cancellationToken));
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetIdentity(out _, out var email)) return Unauthorized();
        var order = await orders.GetForBuyerAsync(id, email, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [AllowAnonymous]
    [HttpGet("deliveryMethods")]
    public async Task<ActionResult<IReadOnlyList<DeliveryMethodResponse>>> GetDeliveryMethods(CancellationToken cancellationToken) =>
        Ok(await orders.GetDeliveryMethodsAsync(cancellationToken));

    private bool TryGetIdentity(out string ownerId, out string email)
    {
        ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
        email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? string.Empty;
        return !string.IsNullOrWhiteSpace(ownerId) && !string.IsNullOrWhiteSpace(email);
    }
}
