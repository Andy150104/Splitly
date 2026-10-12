namespace BillSplitService.Application.Models;

public enum VietQrAccountLookupFailure
{
    None = 0,
    AccountNotFound = 1,
    RateLimited = 2,
    Unavailable = 3,
    NotConfigured = 4,
    PlanUnsupported = 5,
    Unauthorized = 6,
    CreditExhausted = 7
}

public sealed record VietQrAccountLookupResult(
    bool IsSuccess,
    string? AccountName,
    VietQrAccountLookupFailure Failure,
    string? ErrorMessage)
{
    public static VietQrAccountLookupResult Success(string accountName) =>
        new(true, accountName, VietQrAccountLookupFailure.None, null);

    public static VietQrAccountLookupResult Failed(
        VietQrAccountLookupFailure failure,
        string? errorMessage = null) =>
        new(false, null, failure, errorMessage);
}
