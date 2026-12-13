using System.ComponentModel.DataAnnotations;
using ECommerce.Application.Orders;

namespace ECommerce.Application.Payments;

public sealed record CreatePaymentRequest(
    [property: Range(1, int.MaxValue)] int DeliveryMethodId,
    [property: Required] OrderAddressDto ShipToAddress);

public sealed record PaymentIntentResponse(Guid OrderId, string PaymentIntentId, string ClientSecret, decimal Total, string Currency);
public sealed record PaymentIntentResult(string PaymentIntentId, string ClientSecret);
public sealed class PaymentGatewayException(string message) : Exception(message);

public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreateAsync(long amountMinor, string currency, string orderId, CancellationToken cancellationToken);
    Task<PaymentIntentResult> UpdateAsync(long amountMinor, string currency, string paymentIntentId, CancellationToken cancellationToken);
}

public interface IPaymentService
{
    Task<PaymentIntentResponse?> CreateOrUpdateAsync(string ownerId, string email, CreatePaymentRequest request, CancellationToken cancellationToken);
    Task<bool> ApplyPaymentEventAsync(string paymentIntentId, bool succeeded, CancellationToken cancellationToken);
}
