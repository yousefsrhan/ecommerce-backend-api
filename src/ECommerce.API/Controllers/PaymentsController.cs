using System.Security.Claims;
using ECommerce.Application.Payments;
using ECommerce.Infrastructure.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService payments, IOptions<StripeSettings> stripeSettings) : ControllerBase
{
    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(PaymentIntentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status426UpgradeRequired)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PaymentIntentResponse>> CreateOrUpdate([FromBody] CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        if (!Request.IsHttps) return StatusCode(StatusCodes.Status426UpgradeRequired, new ProblemDetails { Title = "HTTPS is required to return a PaymentIntent client secret." });
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (string.IsNullOrWhiteSpace(ownerId) || string.IsNullOrWhiteSpace(email)) return Unauthorized();
        try
        {
            var result = await payments.CreateOrUpdateAsync(ownerId, email, request, cancellationToken);
            if (result is null) return BadRequest(new ProblemDetails { Title = "A non-empty basket is required." });
            Response.Headers.CacheControl = "no-store";
            return Ok(result);
        }
        catch (PaymentValidationException error) { return BadRequest(new ProblemDetails { Title = error.Message }); }
        catch (PaymentGatewayException) { return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails { Title = "The payment provider could not complete the request." }); }
        catch (InvalidOperationException) { return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Title = "Payment processing is not configured." }); }
    }

    [AllowAnonymous]
    [HttpPost("webhook")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        var secret = stripeSettings.Value.WebhookSecret;
        if (string.IsNullOrWhiteSpace(secret)) return StatusCode(StatusCodes.Status503ServiceUnavailable);

        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(cancellationToken);
        var stripeEvent = StripeWebhookVerifier.Verify(json, Request.Headers["Stripe-Signature"].ToString(), secret, DateTimeOffset.UtcNow);
        if (stripeEvent is null) return BadRequest();

        var succeeded = stripeEvent.Type == "payment_intent.succeeded";
        var failed = stripeEvent.Type is "payment_intent.payment_failed" or "payment_intent.canceled";
        if (!succeeded && !failed) return Ok();
        if (string.IsNullOrWhiteSpace(stripeEvent.PaymentIntentId)) return BadRequest();

        // Unknown intents are acknowledged to stop Stripe retrying an event that cannot be mapped.
        await payments.ApplyPaymentEventAsync(stripeEvent.PaymentIntentId, succeeded, cancellationToken);
        return Ok();
    }
}
