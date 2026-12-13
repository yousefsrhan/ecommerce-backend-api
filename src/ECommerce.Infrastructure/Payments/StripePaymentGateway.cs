using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ECommerce.Application.Payments;

namespace ECommerce.Infrastructure.Payments;

internal sealed class StripePaymentGateway(HttpClient http, StripeSettings settings) : IPaymentGateway
{
    public Task<PaymentIntentResult> CreateAsync(long amountMinor, string currency, string orderId, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, "payment_intents", new Dictionary<string, string>
        {
            ["amount"] = amountMinor.ToString(CultureInfo.InvariantCulture),
            ["currency"] = currency.ToLowerInvariant(),
            ["payment_method_types[0]"] = "card",
            ["metadata[order_id]"] = orderId
        }, $"create-{orderId}", cancellationToken);

    public Task<PaymentIntentResult> UpdateAsync(long amountMinor, string currency, string paymentIntentId, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, $"payment_intents/{Uri.EscapeDataString(paymentIntentId)}", new Dictionary<string, string>
        {
            ["amount"] = amountMinor.ToString(CultureInfo.InvariantCulture)
        }, $"update-{paymentIntentId}-{amountMinor.ToString(CultureInfo.InvariantCulture)}", cancellationToken);

    private async Task<PaymentIntentResult> SendAsync(HttpMethod method, string path, Dictionary<string, string> values, string idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.SecretKey))
            throw new InvalidOperationException("Stripe:SecretKey must be configured through a local secret store or environment variable.");
        using var request = new HttpRequestMessage(method, $"https://api.stripe.com/v1/{path}") { Content = new FormUrlEncodedContent(values) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.SecretKey);
        // Stripe deduplicates retries that reuse the same key, so a double-submit cannot create two intents.
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, cancellationToken); }
        catch (HttpRequestException) { throw new PaymentGatewayException("Stripe could not be reached."); }
        using (response)
        {
            if (!response.IsSuccessStatusCode) throw new PaymentGatewayException("Stripe did not accept the PaymentIntent request.");
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            StripeIntentResponse? result;
            try { result = await JsonSerializer.DeserializeAsync<StripeIntentResponse>(stream, cancellationToken: cancellationToken); }
            catch (JsonException) { throw new PaymentGatewayException("Stripe returned an invalid PaymentIntent response."); }
            if (string.IsNullOrWhiteSpace(result?.Id) || string.IsNullOrWhiteSpace(result.ClientSecret))
                throw new PaymentGatewayException("Stripe returned an incomplete PaymentIntent response.");
            return new(result.Id, result.ClientSecret);
        }
    }

    // Stripe serializes PaymentIntent fields as snake_case (for example "client_secret").
    private sealed record StripeIntentResponse(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("client_secret")] string ClientSecret);
}
