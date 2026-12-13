namespace ECommerce.Application.Baskets;

public sealed class BasketService(IBasketRepository repository, BasketOptions options) : IBasketService
{
    public async Task<BasketContentsDto> GetAsync(string ownerId, CancellationToken cancellationToken = default) =>
        await repository.GetAsync(ownerId, cancellationToken) ?? BasketContentsDto.Empty;

    public async Task<BasketContentsDto> PutAsync(string ownerId, BasketContentsDto contents, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contents);
        var normalized = new BasketContentsDto { Items = contents.Items?.ToArray() ?? [] };
        await repository.SetAsync(ownerId, normalized, options.TimeToLive, cancellationToken);
        return normalized;
    }

    public Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(ownerId, cancellationToken);
}
