using BillSplitService.Application.Models;

namespace BillSplitService.Application.Abstractions.Services;

public interface IVietQrService
{
    string BuildPaymentQrImageUrl(
        string bankBin,
        string accountNumber,
        string accountName,
        decimal amount,
        string transferContent);

    Task<IReadOnlyCollection<VietQrBankInfo>> GetSupportedBanksAsync(
        CancellationToken cancellationToken = default);

    Task<VietQrAccountLookupResult> LookupAccountAsync(
        string bankBin,
        string accountNumber,
        CancellationToken cancellationToken = default);
}
