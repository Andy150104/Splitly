using BillSplitService.Application.Models;
using BillSplitService.Domain.Common;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IReadRepository<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    Task<TEntity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<TEntity?> FirstOrDefaultAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TEntity>> ListAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default);

    Task<PagedResult<TEntity>> ListPageAsync(
        ISpecification<TEntity> specification,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(
        ISpecification<TEntity> specification,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
