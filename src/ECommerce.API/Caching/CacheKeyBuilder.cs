using System.Security.Cryptography;
using System.Text;

namespace ECommerce.API.Caching;

public static class CacheKeyBuilder
{
    public static string ForRequest(HttpRequest request)
    {
        var canonicalQuery = string.Join("&", request.Query
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .SelectMany(pair => pair.Value.Order(StringComparer.Ordinal)
                .Select(value => $"{pair.Key.ToLowerInvariant()}={value}")));
        var input = $"{request.PathBase}{request.Path}?{canonicalQuery}";
        return $"http-response:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)))}";
    }
}
