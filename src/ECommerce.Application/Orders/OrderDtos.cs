using System.ComponentModel.DataAnnotations;
using ECommerce.Domain.Entities.Orders;

namespace ECommerce.Application.Orders;

public sealed record OrderAddressDto(
    [property: Required, MaxLength(100)] string FirstName,
    [property: Required, MaxLength(100)] string LastName,
    [property: Required, MaxLength(200)] string Street,
    [property: Required, MaxLength(100)] string City,
    [property: Required, MaxLength(100)] string Country);

public sealed record CreateOrderRequest(
    [property: Range(1, int.MaxValue)] int DeliveryMethodId,
    [property: Required] OrderAddressDto ShipToAddress);

public sealed record OrderItemResponse(int ProductId, string ProductName, string PictureUrl, decimal Price, int Quantity);
public sealed record DeliveryMethodResponse(int Id, string ShortName, string Description, string DeliveryTime, decimal Price);
public sealed record OrderResponse(Guid Id, string BuyerEmail, OrderAddressDto ShipToAddress,
    DeliveryMethodResponse DeliveryMethod, IReadOnlyList<OrderItemResponse> Items, decimal SubTotal,
    decimal Total, DateTimeOffset OrderDate, OrderStatus Status);

public enum OrderErrorKind { Validation, NotFound, Persistence }
public sealed record OrderError(OrderErrorKind Kind, string Message);
public sealed record OrderResult<T>(T? Value, OrderError? Error)
{
    public bool Succeeded => Error is null;
    public static OrderResult<T> Success(T value) => new(value, null);
    public static OrderResult<T> Failure(OrderErrorKind kind, string message) => new(default, new(kind, message));
}
