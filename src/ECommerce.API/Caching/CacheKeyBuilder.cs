using System.Security.Cryptography;
using System.Text;

namespace ECommerce.API.Caching;

public static class CacheKeyBuilder
{
    public static string ForRequest(HttpRequest request)
    {
        var canonicalQuery = string.Join("&", request.Query
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .SelectMany(pair => pair.Value
                .Select(value => $"{Uri.EscapeDataString(pair.Key.ToLowerInvariant())}={Uri.EscapeDataString(value ?? string.Empty)}")));
        var input = $"{request.PathBase}{request.Path}?{canonicalQuery}";
        return $"http-response:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)))}";
    }
}
