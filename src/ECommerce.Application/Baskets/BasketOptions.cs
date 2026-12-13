namespace ECommerce.Application.Baskets;

public sealed class BasketOptions
{
    public const string SectionName = "Basket";
    public int TimeToLiveDays { get; set; } = 7;
    public TimeSpan TimeToLive => TimeSpan.FromDays(TimeToLiveDays);
}
