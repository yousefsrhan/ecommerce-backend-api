namespace ECommerce.Application.Orders;

public interface IOrderService
{
    Task<OrderResult<OrderResponse>> CreateAsync(string ownerId, string email, CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderResponse>> GetForBuyerAsync(string email, CancellationToken cancellationToken = default);
    Task<OrderResponse?> GetForBuyerAsync(Guid id, string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeliveryMethodResponse>> GetDeliveryMethodsAsync(CancellationToken cancellationToken = default);
}
