using ECommerce.Domain.Entities;

namespace ECommerce.Domain.Entities.Orders;

public sealed class Order : BaseEntity<Guid>
{
    private Order() { }

    public Order(string buyerEmail, OrderAddress shipToAddress, ICollection<OrderItem> items,
        DeliveryMethod deliveryMethod, decimal subTotal)
    {
        Id = Guid.NewGuid();
        BuyerEmail = buyerEmail;
        ShipToAddress = shipToAddress;
        Items = items;
        DeliveryMethod = deliveryMethod;
        DeliveryMethodId = deliveryMethod.Id;
        DeliveryMethodPrice = deliveryMethod.Price;
        DeliveryMethodShortName = deliveryMethod.ShortName;
        DeliveryMethodDescription = deliveryMethod.Description;
        DeliveryTime = deliveryMethod.DeliveryTime;
        SubTotal = subTotal;
    }

    public string BuyerEmail { get; set; } = string.Empty;
    public OrderAddress ShipToAddress { get; set; } = new();
    public ICollection<OrderItem> Items { get; set; } = [];
    public int DeliveryMethodId { get; set; }
    public DeliveryMethod DeliveryMethod { get; set; } = null!;
    public decimal DeliveryMethodPrice { get; set; }
    public string DeliveryMethodShortName { get; set; } = string.Empty;
    public string DeliveryMethodDescription { get; set; } = string.Empty;
    public string DeliveryTime { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public DateTimeOffset OrderDate { get; set; } = DateTimeOffset.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string? PaymentIntentId { get; set; }
    public decimal GetTotal() => SubTotal + DeliveryMethodPrice;
}
