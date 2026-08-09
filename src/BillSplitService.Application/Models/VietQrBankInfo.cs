namespace BillSplitService.Application.Models;

public sealed record VietQrBankInfo(
    int Id,
    string Name,
    string Code,
    string Bin,
    string ShortName,
    string? Logo,
    bool TransferSupported,
    bool LookupSupported);
