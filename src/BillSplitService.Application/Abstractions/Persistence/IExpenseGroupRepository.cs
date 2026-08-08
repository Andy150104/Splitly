using BillSplitService.Domain.Entities;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IExpenseGroupRepository : IRepository<ExpenseGroup>
{
    Task<ExpenseGroup?> GetWithMembersByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ExpenseGroup?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<ExpenseGroup>> ListForMemberAsync(
        Guid memberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default);
}
