using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.VietQr.LookupAccount;

public sealed class LookupVietQrAccountHandler(IVietQrService vietQrService)
{
    public async Task<Result<Response>> HandleAsync(
        string bankBin,
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        string normalizedBankBin = bankBin?.Trim() ?? string.Empty;
        if (normalizedBankBin.Length != 6 || normalizedBankBin.Any(character => !char.IsDigit(character)))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidBankBin",
                "Bank BIN must contain exactly 6 digits.");
        }

        string normalizedAccountNumber = (accountNumber ?? string.Empty).Replace(" ", string.Empty).Trim();
        if (normalizedAccountNumber.Length is < 6 or > 19 ||
            normalizedAccountNumber.Any(character => !char.IsDigit(character)))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidAccountNumber",
                "Account number must contain 6 to 19 digits.");
        }

        IReadOnlyCollection<VietQrBankInfo> banks;
        try
        {
            banks = await vietQrService.GetSupportedBanksAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupUnavailable",
                "The bank verification service is temporarily unavailable.");
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
        {
            return Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupUnavailable",
                "The bank verification service is temporarily unavailable.");
        }

        VietQrBankInfo? bank = banks.SingleOrDefault(item => item.Bin == normalizedBankBin);
        if (bank is null)
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidBankBin",
                "The selected bank is not available in the VietQR directory.");
        }

        if (!bank.LookupSupported)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "BankLookupUnsupported",
                "The selected bank does not support account-name lookup.");
        }

        VietQrAccountLookupResult lookup = await vietQrService.LookupAccountAsync(
            normalizedBankBin,
            normalizedAccountNumber,
            cancellationToken);

        if (lookup.IsSuccess && !string.IsNullOrWhiteSpace(lookup.AccountName))
        {
            return Result<Response>.Success(new Response(
                normalizedBankBin,
                bank.Code,
                bank.ShortName,
                normalizedAccountNumber,
                lookup.AccountName.Trim(),
                true));
        }

        return lookup.Failure switch
        {
            VietQrAccountLookupFailure.AccountNotFound => Result<Response>.Failure(
                ResultErrorType.Validation,
                "AccountNotFound",
                "The bank account could not be verified. Check the bank and account number."),
            VietQrAccountLookupFailure.RateLimited => Result<Response>.Failure(
                ResultErrorType.TooManyRequests,
                "AccountLookupRateLimited",
                "Too many account lookup requests. Please try again later."),
            VietQrAccountLookupFailure.CreditExhausted => Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupCreditExhausted",
                "The bank lookup provider has no remaining credit. Top up the server's provider account."),
            VietQrAccountLookupFailure.PlanUnsupported => Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupPlanUnsupported",
                "VietQR rejected account lookup because this API plan is no longer supported. Contact VietQR/Casso to enable a supported lookup plan."),
            VietQrAccountLookupFailure.Unauthorized => Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupCredentialsRejected",
                "The bank lookup provider rejected the lookup credentials or access permission. Check the server credentials and lookup entitlement."),
            VietQrAccountLookupFailure.NotConfigured => Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupUnavailable",
                "Bank account lookup is not configured."),
            _ => Result<Response>.Failure(
                ResultErrorType.ServiceUnavailable,
                "AccountLookupUnavailable",
                "The bank verification service is temporarily unavailable.")
        };
    }

    public sealed record Response(
        string BankBin,
        string BankCode,
        string BankName,
        string AccountNumber,
        string AccountName,
        bool Verified);
}
