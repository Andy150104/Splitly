using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PaymentAccounts.ListPaymentAccounts;

public sealed class ListPaymentAccountsHandler(
    IMemberPaymentAccountRepository paymentAccountRepository)
{
    public async Task<Result<IReadOnlyCollection<Item>>> HandleAsync(
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<MemberPaymentAccount> accounts =
            await paymentAccountRepository.ListByMemberIdAsync(memberId, cancellationToken: cancellationToken);

        IReadOnlyCollection<Item> result = accounts
            .OrderByDescending(account => account.IsDefault)
            .ThenBy(account => account.BankName)
            .Select(account => new Item(
                account.Id,
                account.BankBin,
                account.BankCode,
                account.BankName,
                Mask(account.AccountNumber),
                account.AccountName,
                account.Status.ToString(),
                account.IsDefault))
            .ToArray();

        return Result<IReadOnlyCollection<Item>>.Success(result);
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
        string AccountName,
        string Status,
        bool IsDefault);
}
