using ECommerce.Application.Specifications;
using ECommerce.Domain.Entities.Orders;

namespace ECommerce.Application.Orders;

public sealed class OrdersForBuyerSpecification : BaseSpecification<Order>
{
    public OrdersForBuyerSpecification(string email) : base(order => order.BuyerEmail == email)
    {
        AddInclude(order => order.DeliveryMethod);
        AddInclude(order => order.Items);
    }
}

public sealed class OrderForBuyerSpecification : BaseSpecification<Order>
{
    public OrderForBuyerSpecification(Guid id, string email) : base(order => order.Id == id && order.BuyerEmail == email)
    {
        AddInclude(order => order.DeliveryMethod);
        AddInclude(order => order.Items);
    }
}
