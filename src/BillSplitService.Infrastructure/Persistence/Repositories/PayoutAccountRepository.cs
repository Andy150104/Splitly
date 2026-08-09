using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class PayoutAccountRepository(BillSplitDbContext dbContext)
    : Repository<BeneficiaryPayoutAccount>(dbContext), IPayoutAccountRepository
{
    public async Task<IReadOnlyCollection<BeneficiaryPayoutAccount>> ListByMemberIdAsync(
        Guid memberId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<BeneficiaryPayoutAccount> query = DbContext.BeneficiaryPayoutAccounts
            .Where(account => account.MemberId == memberId);

        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return await query.ToArrayAsync(cancellationToken);
    }

    public Task<BeneficiaryPayoutAccount?> GetDefaultAsync(
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        DbContext.BeneficiaryPayoutAccounts
            .SingleOrDefaultAsync(
                account => account.MemberId == memberId &&
                           account.IsDefault &&
                           account.Status == PayoutAccountStatus.Verified,
                cancellationToken);

    public Task<BeneficiaryPayoutAccount?> GetOwnedByIdAsync(
        Guid memberId,
        Guid id,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<BeneficiaryPayoutAccount> query = DbContext.BeneficiaryPayoutAccounts;
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(
            account => account.Id == id && account.MemberId == memberId,
            cancellationToken);
    }
}
