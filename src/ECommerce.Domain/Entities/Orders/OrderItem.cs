using ECommerce.Domain.Entities;

namespace ECommerce.Domain.Entities.Orders;

public sealed class OrderItem : BaseEntity<int>
{
    public ProductItemOrdered Product { get; set; } = new();
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
