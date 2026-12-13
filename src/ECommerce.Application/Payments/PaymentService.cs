using ECommerce.Application.Baskets;
using ECommerce.Application.Orders;
using ECommerce.Application.Persistence;
using ECommerce.Application.Specifications;
using ECommerce.Domain.Entities.Orders;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Payments;

public sealed class PaymentService(IUnitOfWork unitOfWork, IBasketRepository baskets, IPaymentGateway gateway, string currency) : IPaymentService
{
    public async Task<PaymentIntentResponse?> CreateOrUpdateAsync(string ownerId, string email, CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var basket = await baskets.GetAsync(ownerId, cancellationToken);
        if (basket is null || basket.Items.Count == 0) return null;
        if (basket.Items.Any(item => item.Id < 1 || item.Quantity < 1)) throw new PaymentValidationException("Basket products and quantities must be valid.");

        var ids = basket.Items.Select(x => x.Id).ToHashSet();
        var products = await unitOfWork.GetRepository<Product, int>().GetAllAsync(new ProductsForPaymentSpecification(ids), cancellationToken);
        var byId = products.ToDictionary(x => x.Id);
        if (ids.Any(id => !byId.ContainsKey(id))) throw new PaymentValidationException("The basket contains a product that is no longer available.");
        var delivery = await unitOfWork.GetRepository<DeliveryMethod, int>().GetByIdAsync(request.DeliveryMethodId, cancellationToken);
        if (delivery is null) throw new PaymentValidationException("The selected delivery method is not available.");

        var items = basket.Items.Select(item => new OrderItem
        {
            Quantity = item.Quantity,
            Price = byId[item.Id].Price,
            Product = new ProductItemOrdered { ProductId = item.Id, ProductName = byId[item.Id].Name, PictureUrl = byId[item.Id].PictureUrl }
        }).ToList();
        var subtotal = items.Sum(item => item.Price * item.Quantity);
        var total = subtotal + delivery.Price;
        var amountMinor = ToMinorUnits(total, currency);

        var address = new OrderAddress
        {
            FirstName = request.ShipToAddress.FirstName.Trim(), LastName = request.ShipToAddress.LastName.Trim(),
            Street = request.ShipToAddress.Street.Trim(), City = request.ShipToAddress.City.Trim(), Country = request.ShipToAddress.Country.Trim()
        };
        var orderRepo = unitOfWork.GetRepository<Order, Guid>();
        var existing = await orderRepo.GetByIdAsync(new PendingOrderForBuyerSpecification(email), cancellationToken);
        PaymentIntentResult intent;
        Order order;
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.PaymentIntentId))
        {
            intent = await gateway.UpdateAsync(amountMinor, currency, existing.PaymentIntentId, cancellationToken);
            foreach (var oldItem in existing.Items) unitOfWork.GetRepository<OrderItem, int>().Delete(oldItem);
            existing.ShipToAddress = address;
            existing.Items = items;
            existing.SubTotal = subtotal;
            existing.DeliveryMethodId = delivery.Id;
            existing.DeliveryMethodPrice = delivery.Price;
            existing.DeliveryMethodShortName = delivery.ShortName;
            existing.DeliveryMethodDescription = delivery.Description;
            existing.DeliveryTime = delivery.DeliveryTime;
            order = existing;
            orderRepo.Update(order);
        }
        else
        {
            order = new Order(email, address, items, delivery, subtotal);
            intent = await gateway.CreateAsync(amountMinor, currency, order.Id.ToString("D"), cancellationToken);
            order.PaymentIntentId = intent.PaymentIntentId;
            orderRepo.Add(order);
        }
        if (existing is not null) order.PaymentIntentId = intent.PaymentIntentId;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        // The basket has been converted into an order; keep it if the gateway call above threw.
        await baskets.DeleteAsync(ownerId, cancellationToken);
        return new(order.Id, intent.PaymentIntentId, intent.ClientSecret, total, currency);
    }

    public async Task<bool> ApplyPaymentEventAsync(string paymentIntentId, bool succeeded, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.GetRepository<Order, Guid>();
        var order = await repository.GetByIdAsync(new OrderForPaymentIntentSpecification(paymentIntentId), cancellationToken);
        if (order is null) return false;

        // Stripe retries deliveries. Keep terminal outcomes stable and make repeats idempotent.
        if (order.Status == OrderStatus.Pending)
        {
            order.Status = succeeded ? OrderStatus.PaymentReceived : OrderStatus.PaymentFailed;
            repository.Update(order);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return true;
    }

    public static long ToMinorUnits(decimal amount, string currency)
    {
        var digits = currency.ToLowerInvariant() switch
        {
            "bif" or "clp" or "djf" or "gnf" or "isk" or "jpy" or "kmf" or "krw" or "mga" or "pyg" or "rwf" or "ugx" or "vnd" or "vuv" or "xaf" or "xof" or "xpf" => 0,
            "bhd" or "kwd" or "omr" => 3,
            _ => 2
        };
        var scaled = amount * (decimal)Math.Pow(10, digits);
        if (amount <= 0 || scaled != decimal.Truncate(scaled) || scaled > long.MaxValue)
            throw new PaymentValidationException("The calculated total cannot be represented in the configured currency.");
        return decimal.ToInt64(scaled);
    }
}

public sealed class PaymentValidationException(string message) : Exception(message);

public sealed class ProductsForPaymentSpecification(HashSet<int> ids) : BaseSpecification<Product>(product => ids.Contains(product.Id));

public sealed class PendingOrderForBuyerSpecification : BaseSpecification<Order>
{
    public PendingOrderForBuyerSpecification(string email) : base(order => order.BuyerEmail == email && order.Status == OrderStatus.Pending && order.PaymentIntentId != null)
    { ApplyOrderByDescending(order => order.OrderDate); AddInclude(order => order.Items); }
}

public sealed class OrderForPaymentIntentSpecification(string paymentIntentId) : BaseSpecification<Order>(order => order.PaymentIntentId == paymentIntentId);
