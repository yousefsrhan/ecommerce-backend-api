using ECommerce.Application.Persistence;
using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repositories;

internal sealed class GenericRepository<TEntity, TKey>(StoreDbContext context) : IGenericRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey> where TKey : notnull
{
    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default) =>
        await context.Set<TEntity>().FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);

    public void Add(TEntity entity) => context.Set<TEntity>().Add(entity);
    public void Update(TEntity entity) => context.Set<TEntity>().Update(entity);
    public void Delete(TEntity entity) => context.Set<TEntity>().Remove(entity);
}
