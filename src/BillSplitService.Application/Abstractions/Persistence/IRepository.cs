using BillSplitService.Domain.Common;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IRepository<TEntity> : IReadRepository<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    Task<TEntity?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);
    void RemoveRange(IEnumerable<TEntity> entities);
}
