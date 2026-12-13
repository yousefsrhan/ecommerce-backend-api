namespace ECommerce.Application.Baskets;

public sealed record BasketItemDto(int Id, string ProductName, string PictureUrl, decimal Price, int Quantity);
