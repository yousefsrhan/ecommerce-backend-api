using System.Text.Json;
using ECommerce.Application.Baskets;

namespace ECommerce.Infrastructure.Repositories;

public static class BasketJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(BasketContentsDto contents) => JsonSerializer.Serialize(contents, Options);

    public static BasketContentsDto? Deserialize(string json) => JsonSerializer.Deserialize<BasketContentsDto>(json, Options);
}
