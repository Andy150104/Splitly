using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PayoutAccounts.SetDefaultPayoutAccount;

public sealed class SetDefaultPayoutAccountHandler(
    IPayoutAccountRepository payoutAccountRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<bool>> HandleAsync(
        Guid memberId,
        Guid payoutAccountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<BeneficiaryPayoutAccount> accounts =
            await payoutAccountRepository.ListByMemberIdAsync(memberId, forUpdate: true, cancellationToken: cancellationToken);

        BeneficiaryPayoutAccount? target = accounts.SingleOrDefault(account => account.Id == payoutAccountId);
        if (target is null)
        {
            return Result<bool>.Failure(
                ResultErrorType.NotFound,
                "PayoutAccountNotFound",
                "The specified payout account was not found.");
        }

        foreach (BeneficiaryPayoutAccount account in accounts)
        {
            if (account.Id == payoutAccountId)
            {
                account.MakeDefault();
            }
            else
            {
                account.RemoveDefault();
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
