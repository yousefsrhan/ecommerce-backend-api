using ECommerce.Domain.Entities;

namespace ECommerce.Domain.Entities.Orders;

public sealed class DeliveryMethod : BaseEntity<int>
{
    public string ShortName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DeliveryTime { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
