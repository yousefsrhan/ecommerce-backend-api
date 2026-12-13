using System.Security.Cryptography;
using System.Text;
using ECommerce.API.Controllers;
using ECommerce.Application.Payments;

namespace ECommerce.Tests;

public sealed class PaymentSecurityTests
{
    [Theory]
    [InlineData(12.34, "usd", 1234)]
    [InlineData(120, "jpy", 120)]
    [InlineData(1.234, "bhd", 1234)]
    public void Converts_major_amount_to_minor_units_once(decimal amount, string currency, long expected) =>
        Assert.Equal(expected, PaymentService.ToMinorUnits(amount, currency));

    [Fact]
    public void Rejects_amount_with_precision_unsupported_by_currency() =>
        Assert.Throws<PaymentValidationException>(() => PaymentService.ToMinorUnits(1.001m, "usd"));

    [Fact]
    public void Verifies_signed_stripe_webhook_and_extracts_payment_intent()
    {
        const string secret = "whsec_test_only";
        const string payload = "{\"type\":\"payment_intent.succeeded\",\"data\":{\"object\":{\"id\":\"pi_test\"}}}";
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var timestamp = now.ToUnixTimeSeconds().ToString();
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
        var header = $"t={timestamp},v1={Convert.ToHexString(digest).ToLowerInvariant()}";

        var result = StripeWebhookVerifier.Verify(payload, header, secret, now);

        Assert.Equal(new VerifiedStripeEvent("payment_intent.succeeded", "pi_test"), result);
    }

    [Fact]
    public void Rejects_tampered_or_stale_webhook()
    {
        const string secret = "whsec_test_only";
        const string payload = "{\"type\":\"payment_intent.payment_failed\",\"data\":{\"object\":{\"id\":\"pi_test\"}}}";
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var timestamp = now.AddMinutes(-10).ToUnixTimeSeconds().ToString();
        var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
        var header = $"t={timestamp},v1={Convert.ToHexString(digest).ToLowerInvariant()}";

        Assert.Null(StripeWebhookVerifier.Verify(payload, header, secret, now));
        Assert.Null(StripeWebhookVerifier.Verify(payload + " ", header, secret, now.AddMinutes(-10)));
    }
}
