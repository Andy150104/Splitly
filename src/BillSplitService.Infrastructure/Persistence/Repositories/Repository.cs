using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal class Repository<TEntity>(BillSplitDbContext dbContext) : IRepository<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    protected BillSplitDbContext DbContext { get; } = dbContext;
    protected DbSet<TEntity> Entities { get; } = dbContext.Set<TEntity>();

    public Task<TEntity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        Entities
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<TEntity?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        Entities.FindAsync([id], cancellationToken).AsTask();

    public Task<TEntity?> FirstOrDefaultAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default) =>
        ApplySpecification(specification).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TEntity>> ListAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default) =>
        await ApplySpecification(specification).ToListAsync(cancellationToken);

    public async Task<PagedResult<TEntity>> ListPageAsync(
        ISpecification<TEntity> specification,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(pageRequest);

        if (specification.OrderBy is null && specification.OrderByDescending is null)
        {
            throw new InvalidOperationException(
                "Paged queries require deterministic ordering in the specification.");
        }

        int totalCount = await CountAsync(specification, cancellationToken);
        IReadOnlyList<TEntity> items = await ApplySpecification(specification)
            .Skip(pageRequest.Skip)
            .Take(pageRequest.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TEntity>(
            items,
            totalCount,
            pageRequest.PageNumber,
            pageRequest.PageSize);
    }

    public Task<int> CountAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default) =>
        ApplyCriteria(specification).CountAsync(cancellationToken);

    public Task<bool> AnyAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default) =>
        ApplyCriteria(specification).AnyAsync(cancellationToken);

    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        Entities.AsNoTracking().AnyAsync(entity => entity.Id == id, cancellationToken);

    public async Task AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await Entities.AddAsync(entity, cancellationToken);
    }

    public Task AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);
        return Entities.AddRangeAsync(entities, cancellationToken);
    }

    public void Update(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        Entities.Update(entity);
    }

    public void Remove(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        Entities.Remove(entity);
    }

    public void RemoveRange(IEnumerable<TEntity> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        Entities.RemoveRange(entities);
    }

    private IQueryable<TEntity> ApplySpecification(ISpecification<TEntity> specification) =>
        SpecificationEvaluator<TEntity>.GetQuery(Entities, specification);

    private IQueryable<TEntity> ApplyCriteria(ISpecification<TEntity> specification)
    {
        ArgumentNullException.ThrowIfNull(specification);

        return SpecificationEvaluator<TEntity>
            .ApplyCriteria(Entities.AsNoTracking(), specification);
    }
}
