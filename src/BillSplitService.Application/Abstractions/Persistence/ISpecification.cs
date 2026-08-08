using System.Linq.Expressions;
using BillSplitService.Domain.Common;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface ISpecification<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    Expression<Func<TEntity, bool>>? Criteria { get; }
    IReadOnlyList<Expression<Func<TEntity, object>>> Includes { get; }
    Expression<Func<TEntity, object>>? OrderBy { get; }
    Expression<Func<TEntity, object>>? OrderByDescending { get; }
    bool IsNoTracking { get; }
}
