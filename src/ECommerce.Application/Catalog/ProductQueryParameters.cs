namespace ECommerce.Application.Catalog;

public sealed class ProductQueryParameters
{
    public const int DefaultPageSize = 5;
    public const int MaximumPageSize = 10;

    private int pageIndex = 1;
    private int pageSize = DefaultPageSize;

    public int? BrandId { get; set; }
    public int? TypeId { get; set; }
    public string? SearchValue { get; set; }
    public ProductSortOption Sort { get; set; }

    public int PageIndex
    {
        get => pageIndex;
        set => pageIndex = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => pageSize;
        set => pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaximumPageSize);
    }
}
