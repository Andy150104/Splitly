using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.VietQr.ListBanks;

public sealed class ListVietQrBanksHandler(IVietQrService vietQrService)
{
    public Task<IReadOnlyCollection<VietQrBankInfo>> HandleAsync(
        CancellationToken cancellationToken = default) =>
        vietQrService.GetSupportedBanksAsync(cancellationToken);
}
