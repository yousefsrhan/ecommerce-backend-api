using ECommerce.Domain.Entities;

namespace ECommerce.Application.Persistence;

public interface IUnitOfWork
{
    IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : BaseEntity<TKey> where TKey : notnull;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
