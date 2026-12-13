namespace ECommerce.Application.Baskets;

public interface IBasketService
{
    Task<BasketContentsDto> GetAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<BasketContentsDto> PutAsync(string ownerId, BasketContentsDto contents, CancellationToken cancellationToken = default);
    Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default);
}
