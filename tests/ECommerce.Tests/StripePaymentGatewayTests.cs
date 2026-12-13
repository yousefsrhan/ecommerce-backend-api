using System.Net;
using System.Text;
using ECommerce.Application.Payments;
using ECommerce.Infrastructure.Payments;

namespace ECommerce.Tests;

public sealed class StripePaymentGatewayTests
{
    [Fact]
    public async Task Create_sends_minor_units_and_reads_snake_case_client_secret()
    {
        var handler = new StubHandler(_ => StripeResponse("""{"id":"pi_test","object":"payment_intent","client_secret":"pi_test_secret_abc"}"""));
        var gateway = new StripePaymentGateway(new HttpClient(handler), new StripeSettings { SecretKey = "sk_test_fake" });

        var result = await gateway.CreateAsync(1234, "USD", "5f6b1c9e-0000-0000-0000-000000000001", default);

        Assert.Equal("pi_test", result.PaymentIntentId);
        Assert.Equal("pi_test_secret_abc", result.ClientSecret);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.EndsWith("/v1/payment_intents", handler.LastRequest.RequestUri!.AbsolutePath);
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
        Assert.Equal("sk_test_fake", handler.LastRequest.Headers.Authorization.Parameter);
        Assert.Equal("create-5f6b1c9e-0000-0000-0000-000000000001", handler.LastRequest.Headers.GetValues("Idempotency-Key").Single());
        var form = ParseForm(handler.LastRequestBody);
        Assert.Equal("1234", form["amount"]);
        Assert.Equal("usd", form["currency"]);
        Assert.Equal("card", form["payment_method_types[0]"]);
        Assert.Equal("5f6b1c9e-0000-0000-0000-000000000001", form["metadata[order_id]"]);
    }

    [Fact]
    public async Task Update_targets_the_existing_intent()
    {
        var handler = new StubHandler(_ => StripeResponse("""{"id":"pi_existing","client_secret":"pi_existing_secret"}"""));
        var gateway = new StripePaymentGateway(new HttpClient(handler), new StripeSettings { SecretKey = "sk_test_fake" });

        var result = await gateway.UpdateAsync(999, "usd", "pi_existing", default);

        Assert.Equal("pi_existing", result.PaymentIntentId);
        Assert.Equal("pi_existing_secret", result.ClientSecret);
        Assert.EndsWith("/v1/payment_intents/pi_existing", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.Equal("update-pi_existing-999", handler.LastRequest.Headers.GetValues("Idempotency-Key").Single());
    }

    [Fact]
    public async Task Provider_errors_and_malformed_responses_raise_gateway_exception()
    {
        var rejected = new StripePaymentGateway(
            new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest))),
            new StripeSettings { SecretKey = "sk_test_fake" });
        await Assert.ThrowsAsync<PaymentGatewayException>(() => rejected.CreateAsync(100, "usd", "order", default));

        var malformed = new StripePaymentGateway(
            new HttpClient(new StubHandler(_ => StripeResponse("not-json"))),
            new StripeSettings { SecretKey = "sk_test_fake" });
        await Assert.ThrowsAsync<PaymentGatewayException>(() => malformed.CreateAsync(100, "usd", "order", default));

        var incomplete = new StripePaymentGateway(
            new HttpClient(new StubHandler(_ => StripeResponse("""{"id":"pi_test"}"""))),
            new StripeSettings { SecretKey = "sk_test_fake" });
        await Assert.ThrowsAsync<PaymentGatewayException>(() => incomplete.CreateAsync(100, "usd", "order", default));
    }

    [Fact]
    public async Task Missing_secret_key_is_a_configuration_error()
    {
        var gateway = new StripePaymentGateway(
            new HttpClient(new StubHandler(_ => StripeResponse("""{"id":"pi","client_secret":"cs"}"""))),
            new StripeSettings());

        await Assert.ThrowsAsync<InvalidOperationException>(() => gateway.CreateAsync(100, "usd", "order", default));
    }

    private static HttpResponseMessage StripeResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static Dictionary<string, string> ParseForm(string body) =>
        body.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(parts => Uri.UnescapeDataString(parts[0]), parts => Uri.UnescapeDataString(parts.ElementAtOrDefault(1) ?? string.Empty));

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastRequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content is not null) LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return respond(request);
        }
    }
}
