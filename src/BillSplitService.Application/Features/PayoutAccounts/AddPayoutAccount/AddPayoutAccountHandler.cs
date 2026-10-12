using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Application.Features.VietQr.LookupAccount;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PayoutAccounts.AddPayoutAccount;

public sealed class AddPayoutAccountHandler(
    IMemberRepository memberRepository,
    IPayoutAccountRepository payoutAccountRepository,
    LookupVietQrAccountHandler lookupAccountHandler,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<Response>> HandleAsync(
        Guid memberId,
        Request request,
        CancellationToken cancellationToken = default)
    {
        Member? member = await memberRepository.GetByIdAsync(memberId, cancellationToken);
        if (member is null || !member.IsActive)
        {
            return Result<Response>.Failure(
                ResultErrorType.NotFound,
                "MemberNotFound",
                "The member was not found or is inactive.");
        }

        Result<LookupVietQrAccountHandler.Response> lookupResult = await lookupAccountHandler.HandleAsync(
            request.BankBin,
            request.AccountNumber,
            cancellationToken);
        if (!lookupResult.IsSuccess || lookupResult.Value is null)
        {
            return Result<Response>.Failure(
                lookupResult.ErrorType ?? ResultErrorType.Validation,
                lookupResult.ErrorCode ?? "AccountLookupFailed",
                lookupResult.ErrorMessage ?? "The bank account could not be verified.");
        }

        try
        {
            IReadOnlyCollection<BeneficiaryPayoutAccount> existingAccounts =
                await payoutAccountRepository.ListByMemberIdAsync(memberId, forUpdate: true, cancellationToken: cancellationToken);

            bool isFirst = existingAccounts.Count == 0;
            bool setAsDefault = request.IsDefault || isFirst;

            if (setAsDefault)
            {
                foreach (BeneficiaryPayoutAccount existing in existingAccounts)
                {
                    existing.RemoveDefault();
                }
            }

            var newAccount = new BeneficiaryPayoutAccount(
                memberId,
                lookupResult.Value.BankBin,
                lookupResult.Value.BankCode,
                lookupResult.Value.BankName,
                lookupResult.Value.AccountNumber,
                lookupResult.Value.AccountName,
                setAsDefault);

            await payoutAccountRepository.AddAsync(newAccount, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Response>.Success(new Response(
                newAccount.Id,
                newAccount.BankBin,
                newAccount.BankCode,
                newAccount.BankName,
                Mask(newAccount.AccountNumber),
                newAccount.AccountHolderName,
                newAccount.IsDefault,
                newAccount.Status.ToString()));
        }
        catch (ArgumentException exception)
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidPayoutAccountData",
                exception.Message);
        }
    }

    private static string Mask(string accountNumber) =>
        accountNumber.Length <= 4
            ? new string('*', accountNumber.Length)
            : new string('*', accountNumber.Length - 4) + accountNumber[^4..];

    public sealed record Request(
        string BankBin,
        string AccountNumber,
        bool IsDefault);

    public sealed record Response(
        Guid Id,
        string BankBin,
        string BankCode,
        string BankName,
        string AccountNumberMasked,
        string AccountHolderName,
        bool IsDefault,
        string Status);
}
