using ECommerce.Application.Specifications;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Specifications;

internal static class SpecificationEvaluator
{
    public static IQueryable<TEntity> Apply<TEntity>(IQueryable<TEntity> query, ISpecification<TEntity> specification) where TEntity : class
    {
        query = ApplyCriteria(query, specification);

        foreach (var include in specification.Includes)
        {
            query = query.Include(include);
        }

        if (specification.OrderBy is not null)
        {
            var ordered = query.OrderBy(specification.OrderBy);
            query = specification.ThenBy is null ? ordered : ordered.ThenBy(specification.ThenBy);
        }
        else if (specification.OrderByDescending is not null)
        {
            var ordered = query.OrderByDescending(specification.OrderByDescending);
            query = specification.ThenBy is null ? ordered : ordered.ThenBy(specification.ThenBy);
        }

        if (specification.IsPaginated)
        {
            query = query.Skip(specification.Skip).Take(specification.Take);
        }

        return query;
    }

    public static IQueryable<TEntity> ApplyCriteria<TEntity>(IQueryable<TEntity> query, ISpecification<TEntity> specification) where TEntity : class =>
        specification.Criteria is null ? query : query.Where(specification.Criteria);
}
