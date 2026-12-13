using ECommerce.Application.Baskets;
using StackExchange.Redis;

namespace ECommerce.Infrastructure.Repositories;

public sealed class RedisBasketRepository(IConnectionMultiplexer redis) : IBasketRepository
{
    private readonly IDatabase _database = redis.GetDatabase();

    public async Task<BasketContentsDto?> GetAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var value = await _database.StringGetAsync(Key(ownerId));
        cancellationToken.ThrowIfCancellationRequested();
        return value.IsNull ? null : BasketJsonSerializer.Deserialize(value.ToString());
    }

    public async Task SetAsync(string ownerId, BasketContentsDto contents, TimeSpan timeToLive, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (timeToLive <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeToLive));
        await _database.StringSetAsync(Key(ownerId), BasketJsonSerializer.Serialize(contents), timeToLive);
        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _database.KeyDeleteAsync(Key(ownerId));
        cancellationToken.ThrowIfCancellationRequested();
    }

    public static RedisKey Key(string ownerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        return $"basket:{ownerId}";
    }
}
