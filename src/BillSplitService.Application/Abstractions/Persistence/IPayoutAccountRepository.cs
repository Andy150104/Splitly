using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IPayoutAccountRepository : IRepository<BeneficiaryPayoutAccount>
{
    Task<IReadOnlyCollection<BeneficiaryPayoutAccount>> ListByMemberIdAsync(
        Guid memberId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<BeneficiaryPayoutAccount?> GetDefaultAsync(
        Guid memberId,
        CancellationToken cancellationToken = default);

    Task<BeneficiaryPayoutAccount?> GetOwnedByIdAsync(
        Guid memberId,
        Guid id,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);
}
