using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IMemberPaymentAccountRepository : IRepository<MemberPaymentAccount>
{
    Task<IReadOnlyCollection<MemberPaymentAccount>> ListByMemberIdAsync(
        Guid memberId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<MemberPaymentAccount?> GetDefaultConnectedAsync(
        Guid memberId,
        CancellationToken cancellationToken = default);

    Task<MemberPaymentAccount?> GetOwnedByIdAsync(
        Guid memberId,
        Guid paymentAccountId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);
}
