using ECommerce.Application.Persistence;
using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Data;

namespace ECommerce.Infrastructure.Repositories;

internal sealed class UnitOfWork(StoreDbContext context) : IUnitOfWork
{
    private readonly Dictionary<Type, object> repositories = [];

    public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : BaseEntity<TKey> where TKey : notnull
    {
        if (!repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = new GenericRepository<TEntity, TKey>(context);
            repositories.Add(typeof(TEntity), repository);
        }

        return (IGenericRepository<TEntity, TKey>)repository;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => context.SaveChangesAsync(cancellationToken);
}
