using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal static class SpecificationEvaluator<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    public static IQueryable<TEntity> GetQuery(
        IQueryable<TEntity> inputQuery,
        ISpecification<TEntity> specification)
    {
        ArgumentNullException.ThrowIfNull(inputQuery);
        ArgumentNullException.ThrowIfNull(specification);

        IQueryable<TEntity> query = ApplyCriteria(inputQuery, specification);

        if (specification.IsNoTracking)
        {
            query = query.AsNoTracking();
        }

        foreach (var includeExpression in specification.Includes)
        {
            query = query.Include(includeExpression);
        }

        if (specification.OrderBy is not null)
        {
            query = query.OrderBy(specification.OrderBy);
        }
        else if (specification.OrderByDescending is not null)
        {
            query = query.OrderByDescending(specification.OrderByDescending);
        }

        return query;
    }

    public static IQueryable<TEntity> ApplyCriteria(
        IQueryable<TEntity> inputQuery,
        ISpecification<TEntity> specification) =>
        specification.Criteria is null
            ? inputQuery
            : inputQuery.Where(specification.Criteria);
}
