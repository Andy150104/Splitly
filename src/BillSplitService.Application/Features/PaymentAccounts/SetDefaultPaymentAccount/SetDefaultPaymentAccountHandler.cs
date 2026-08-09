using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PaymentAccounts.SetDefaultPaymentAccount;

public sealed class SetDefaultPaymentAccountHandler(
    IMemberPaymentAccountRepository paymentAccountRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<bool>> HandleAsync(
        Guid memberId,
        Guid paymentAccountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<MemberPaymentAccount> accounts =
            await paymentAccountRepository.ListByMemberIdAsync(
                memberId,
                forUpdate: true,
                cancellationToken);

        MemberPaymentAccount? target = accounts.SingleOrDefault(account => account.Id == paymentAccountId);
        if (target is null)
        {
            return Result<bool>.Failure(
                ResultErrorType.NotFound,
                "PaymentAccountNotFound",
                "The payment account was not found.");
        }

        if (!target.IsConnected)
        {
            return Result<bool>.Failure(
                ResultErrorType.Conflict,
                "PaymentAccountNotConnected",
                "Only a connected payment account can be selected as default.");
        }

        foreach (MemberPaymentAccount account in accounts)
        {
            if (account.Id == target.Id)
            {
                account.MakeDefault();
            }
            else if (account.IsDefault)
            {
                account.RemoveDefault();
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
