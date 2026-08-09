using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class MemberPaymentAccountRepository(BillSplitDbContext dbContext)
    : Repository<MemberPaymentAccount>(dbContext), IMemberPaymentAccountRepository
{
    public async Task<IReadOnlyCollection<MemberPaymentAccount>> ListByMemberIdAsync(
        Guid memberId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MemberPaymentAccount> query = DbContext.MemberPaymentAccounts
            .Where(account => account.MemberId == memberId);
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return await query.ToArrayAsync(cancellationToken);
    }

    public Task<MemberPaymentAccount?> GetDefaultConnectedAsync(
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        DbContext.MemberPaymentAccounts
            .SingleOrDefaultAsync(
                account => account.MemberId == memberId &&
                           account.IsDefault &&
                           account.Status == PaymentAccountStatus.Connected,
                cancellationToken);

    public Task<MemberPaymentAccount?> GetOwnedByIdAsync(
        Guid memberId,
        Guid paymentAccountId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<MemberPaymentAccount> query = DbContext.MemberPaymentAccounts;
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(
            account => account.Id == paymentAccountId && account.MemberId == memberId,
            cancellationToken);
    }
}
