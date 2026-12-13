using ECommerce.Domain.Entities;

namespace ECommerce.Application.Persistence;

public interface IGenericRepository<TEntity, in TKey> where TEntity : BaseEntity<TKey> where TKey : notnull
{
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
    void Add(TEntity entity);
    void Update(TEntity entity);
    void Delete(TEntity entity);
}
