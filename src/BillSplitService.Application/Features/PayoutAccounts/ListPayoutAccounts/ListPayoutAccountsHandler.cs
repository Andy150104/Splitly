using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PayoutAccounts.ListPayoutAccounts;

public sealed class ListPayoutAccountsHandler(
    IPayoutAccountRepository payoutAccountRepository)
{
    public async Task<Result<IReadOnlyCollection<Item>>> HandleAsync(
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<BeneficiaryPayoutAccount> accounts =
            await payoutAccountRepository.ListByMemberIdAsync(memberId, cancellationToken: cancellationToken);

        IReadOnlyCollection<Item> items = accounts
            .OrderByDescending(account => account.IsDefault)
            .ThenBy(account => account.BankName)
            .Select(account => new Item(
                account.Id,
                account.BankBin,
                account.BankCode,
                account.BankName,
                Mask(account.AccountNumber),
                account.AccountHolderName,
                account.IsDefault,
                account.Status.ToString()))
            .ToArray();

        return Result<IReadOnlyCollection<Item>>.Success(items);
    }

    private static string Mask(string accountNumber) =>
        accountNumber.Length <= 4
            ? new string('*', accountNumber.Length)
            : new string('*', accountNumber.Length - 4) + accountNumber[^4..];

    public sealed record Item(
        Guid Id,
        string BankBin,
        string BankCode,
        string BankName,
        string AccountNumberMasked,
        string AccountHolderName,
        bool IsDefault,
        string Status);
}
