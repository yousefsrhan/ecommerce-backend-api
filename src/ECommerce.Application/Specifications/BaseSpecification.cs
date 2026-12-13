using System.Linq.Expressions;

namespace ECommerce.Application.Specifications;

public abstract class BaseSpecification<TEntity>(Expression<Func<TEntity, bool>>? criteria = null) : ISpecification<TEntity>
    where TEntity : class
{
    private readonly List<Expression<Func<TEntity, object>>> includes = [];

    public Expression<Func<TEntity, bool>>? Criteria { get; } = criteria;
    public IReadOnlyList<Expression<Func<TEntity, object>>> Includes => includes;
    public Expression<Func<TEntity, object>>? OrderBy { get; private set; }
    public Expression<Func<TEntity, object>>? OrderByDescending { get; private set; }
    public Expression<Func<TEntity, object>>? ThenBy { get; private set; }
    public int Skip { get; private set; }
    public int Take { get; private set; }
    public bool IsPaginated { get; private set; }

    protected void AddInclude(Expression<Func<TEntity, object>> include) => includes.Add(include);
    protected void ApplyOrderBy(Expression<Func<TEntity, object>> orderBy) => OrderBy = orderBy;
    protected void ApplyOrderByDescending(Expression<Func<TEntity, object>> orderBy) => OrderByDescending = orderBy;
    protected void ApplyThenBy(Expression<Func<TEntity, object>> thenBy) => ThenBy = thenBy;

    protected void ApplyPaging(int pageIndex, int pageSize)
    {
        Skip = (int)Math.Min(((long)pageIndex - 1) * pageSize, int.MaxValue);
        Take = pageSize;
        IsPaginated = true;
    }
}
