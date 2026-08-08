using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class ExpenseGroupRepository(BillSplitDbContext dbContext)
    : Repository<ExpenseGroup>(dbContext), IExpenseGroupRepository
{
    public Task<ExpenseGroup?> GetWithMembersByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        DbContext.ExpenseGroups
            .Include(group => group.Members)
            .ThenInclude(membership => membership.Member)
            .SingleOrDefaultAsync(group => group.Id == id, cancellationToken);

    public Task<ExpenseGroup?> GetDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        DbContext.ExpenseGroups
            .AsNoTracking()
            .AsSplitQuery()
            .Include(group => group.Members)
            .ThenInclude(membership => membership.Member)
            .Include(group => group.Bills)
            .ThenInclude(bill => bill.Splits)
            .SingleOrDefaultAsync(group => group.Id == id, cancellationToken);

    public async Task<PagedResult<ExpenseGroup>> ListForMemberAsync(
        Guid memberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default)
    {
        var query = DbContext.ExpenseGroups
            .AsNoTracking()
            .Where(group => group.Members.Any(membership =>
                membership.MemberId == memberId &&
                membership.Status != Domain.Enums.GroupMemberStatus.Removed));

        int totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(group => group.Members)
            .Include(group => group.Bills)
            .OrderByDescending(group => group.UpdatedAtUtc ?? group.CreatedAtUtc)
            .Skip(pageRequest.Skip)
            .Take(pageRequest.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ExpenseGroup>(items, totalCount, pageRequest.PageNumber, pageRequest.PageSize);
    }
}
