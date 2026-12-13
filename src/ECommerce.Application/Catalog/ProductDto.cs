namespace ECommerce.Application.Catalog;

public sealed class ProductDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string PictureUrl { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string? ProductBrand { get; init; }
    public string? ProductType { get; init; }
}

public sealed record BrandDto(int Id, string Name);

public sealed record TypeDto(int Id, string Name);
