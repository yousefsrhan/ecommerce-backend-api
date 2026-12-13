namespace ECommerce.Application.Catalog;

public sealed record PaginatedResult<T>(int PageIndex, int PageSize, int Count, IReadOnlyList<T> Data);
