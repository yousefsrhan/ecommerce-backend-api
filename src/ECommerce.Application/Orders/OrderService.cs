using ECommerce.Application.Baskets;
using ECommerce.Application.Persistence;
using ECommerce.Domain.Entities.Orders;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Orders;

public sealed class OrderService(IUnitOfWork unitOfWork, IBasketRepository baskets) : IOrderService
{
    public async Task<OrderResult<OrderResponse>> CreateAsync(string ownerId, string email, CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var basket = await baskets.GetAsync(ownerId, cancellationToken);
        if (basket is null || basket.Items.Count == 0)
            return OrderResult<OrderResponse>.Failure(OrderErrorKind.Validation, "A non-empty basket is required.");
        if (basket.Items.Any(item => item.Id < 1 || item.Quantity < 1))
            return OrderResult<OrderResponse>.Failure(OrderErrorKind.Validation, "Basket products and quantities must be valid.");

        var productIds = basket.Items.Select(item => item.Id).ToHashSet();
        var products = await unitOfWork.GetRepository<Product, int>().GetAllAsync(new ProductsForOrderSpecification(productIds), cancellationToken);
        var productsById = products.ToDictionary(product => product.Id);
        if (productIds.Any(id => !productsById.ContainsKey(id)))
            return OrderResult<OrderResponse>.Failure(OrderErrorKind.Validation, "The basket contains a product that is no longer available.");

        var delivery = await unitOfWork.GetRepository<DeliveryMethod, int>().GetByIdAsync(request.DeliveryMethodId, cancellationToken);
        if (delivery is null)
            return OrderResult<OrderResponse>.Failure(OrderErrorKind.Validation, "The selected delivery method is not available.");

        var items = basket.Items.Select(item =>
        {
            var product = productsById[item.Id];
            return new OrderItem
            {
                Quantity = item.Quantity,
                Price = product.Price,
                Product = new ProductItemOrdered { ProductId = product.Id, ProductName = product.Name, PictureUrl = product.PictureUrl }
            };
        }).ToList();
        var subtotal = items.Sum(item => item.Price * item.Quantity);
        var address = new OrderAddress
        {
            FirstName = request.ShipToAddress.FirstName.Trim(), LastName = request.ShipToAddress.LastName.Trim(),
            Street = request.ShipToAddress.Street.Trim(), City = request.ShipToAddress.City.Trim(), Country = request.ShipToAddress.Country.Trim()
        };
        var order = new Order(email, address, items, delivery, subtotal);
        unitOfWork.GetRepository<Order, Guid>().Add(order);
        if (await unitOfWork.SaveChangesAsync(cancellationToken) == 0)
            return OrderResult<OrderResponse>.Failure(OrderErrorKind.Persistence, "Order could not be saved.");

        await baskets.DeleteAsync(ownerId, cancellationToken);
        return OrderResult<OrderResponse>.Success(Map(order));
    }

    public async Task<IReadOnlyList<OrderResponse>> GetForBuyerAsync(string email, CancellationToken cancellationToken = default) =>
        (await unitOfWork.GetRepository<Order, Guid>().GetAllAsync(new OrdersForBuyerSpecification(email), cancellationToken)).Select(Map).ToArray();

    public async Task<OrderResponse?> GetForBuyerAsync(Guid id, string email, CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.GetRepository<Order, Guid>().GetByIdAsync(new OrderForBuyerSpecification(id, email), cancellationToken);
        return order is null ? null : Map(order);
    }

    public async Task<IReadOnlyList<DeliveryMethodResponse>> GetDeliveryMethodsAsync(CancellationToken cancellationToken = default) =>
        (await unitOfWork.GetRepository<DeliveryMethod, int>().GetAllAsync(cancellationToken)).Select(Map).ToArray();

    private static OrderResponse Map(Order order) => new(order.Id, order.BuyerEmail,
        new(order.ShipToAddress.FirstName, order.ShipToAddress.LastName, order.ShipToAddress.Street, order.ShipToAddress.City, order.ShipToAddress.Country),
        new(order.DeliveryMethodId, order.DeliveryMethodShortName, order.DeliveryMethodDescription, order.DeliveryTime, order.DeliveryMethodPrice), order.Items.Select(item => new OrderItemResponse(item.Product.ProductId, item.Product.ProductName,
            item.Product.PictureUrl, item.Price, item.Quantity)).ToArray(), order.SubTotal, order.GetTotal(), order.OrderDate, order.Status);

    private static DeliveryMethodResponse Map(DeliveryMethod delivery) => new(delivery.Id, delivery.ShortName, delivery.Description, delivery.DeliveryTime, delivery.Price);
}

public sealed class ProductsForOrderSpecification : ECommerce.Application.Specifications.BaseSpecification<Product>
{
    public ProductsForOrderSpecification(HashSet<int> productIds) : base(product => productIds.Contains(product.Id)) { }
}
