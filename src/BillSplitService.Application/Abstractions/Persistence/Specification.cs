using System.Linq.Expressions;
using BillSplitService.Domain.Common;

namespace BillSplitService.Application.Abstractions.Persistence;

public abstract class Specification<TEntity> : ISpecification<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    private readonly List<Expression<Func<TEntity, object>>> _includes = [];

    protected Specification()
    {
    }

    protected Specification(Expression<Func<TEntity, bool>> criteria)
    {
        Criteria = criteria ?? throw new ArgumentNullException(nameof(criteria));
    }

    public Expression<Func<TEntity, bool>>? Criteria { get; }
    public IReadOnlyList<Expression<Func<TEntity, object>>> Includes => _includes;
    public Expression<Func<TEntity, object>>? OrderBy { get; private set; }
    public Expression<Func<TEntity, object>>? OrderByDescending { get; private set; }
    public bool IsNoTracking { get; private set; } = true;

    protected void AddInclude(Expression<Func<TEntity, object>> includeExpression)
    {
        ArgumentNullException.ThrowIfNull(includeExpression);
        _includes.Add(includeExpression);
    }

    protected void ApplyOrderBy(Expression<Func<TEntity, object>> orderExpression)
    {
        ArgumentNullException.ThrowIfNull(orderExpression);
        OrderBy = orderExpression;
        OrderByDescending = null;
    }

    protected void ApplyOrderByDescending(Expression<Func<TEntity, object>> orderExpression)
    {
        ArgumentNullException.ThrowIfNull(orderExpression);
        OrderByDescending = orderExpression;
        OrderBy = null;
    }

    protected void UseTracking() => IsNoTracking = false;
}
