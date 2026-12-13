using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.Baskets;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BasketContentsDto
{
    [JsonRequired]
    [Required]
    public IReadOnlyList<BasketItemDto> Items { get; init; } = [];

    public static BasketContentsDto Empty { get; } = new() { Items = [] };
}
