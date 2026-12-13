namespace ECommerce.Application.Baskets;

public interface IBasketRepository
{
    Task<BasketContentsDto?> GetAsync(string ownerId, CancellationToken cancellationToken = default);
    Task SetAsync(string ownerId, BasketContentsDto contents, TimeSpan timeToLive, CancellationToken cancellationToken = default);
    Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default);
}
