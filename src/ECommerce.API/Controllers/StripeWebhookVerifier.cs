using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ECommerce.API.Controllers;

public sealed record VerifiedStripeEvent(string Type, string? PaymentIntentId);

public static class StripeWebhookVerifier
{
    public static VerifiedStripeEvent? Verify(string payload, string signatureHeader, string secret, DateTimeOffset now, TimeSpan? tolerance = null)
    {
        if (string.IsNullOrWhiteSpace(payload) || string.IsNullOrWhiteSpace(signatureHeader) || string.IsNullOrWhiteSpace(secret)) return null;
        string? timestampText = null;
        var signatures = new List<string>();
        foreach (var part in signatureHeader.Split(','))
        {
            var pair = part.Split('=', 2);
            if (pair.Length != 2) continue;
            if (pair[0] == "t") timestampText = pair[1];
            if (pair[0] == "v1") signatures.Add(pair[1]);
        }
        if (!long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp) || signatures.Count == 0) return null;
        DateTimeOffset eventTime;
        try { eventTime = DateTimeOffset.FromUnixTimeSeconds(timestamp); }
        catch (ArgumentOutOfRangeException) { return null; }
        if ((now - eventTime).Duration() > (tolerance ?? TimeSpan.FromMinutes(5))) return null;

        var signedPayload = Encoding.UTF8.GetBytes($"{timestampText}.{payload}");
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signedPayload);
        var valid = signatures.Any(signature =>
        {
            try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature)); }
            catch (FormatException) { return false; }
        });
        if (!valid) return null;

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            var type = root.GetProperty("type").GetString();
            if (string.IsNullOrWhiteSpace(type)) return null;
            string? intentId = null;
            if (root.TryGetProperty("data", out var data) && data.TryGetProperty("object", out var obj) && obj.TryGetProperty("id", out var id))
                intentId = id.GetString();
            return new(type, intentId);
        }
        catch (JsonException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (KeyNotFoundException) { return null; }
    }
}
