using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Features.VietQr.LookupAccount;
using BillSplitService.Application.Models;

namespace BillSplitService.UnitTests;

public sealed class VietQrAccountLookupHandlerTests
{
    private const string BankBin = "970436";
    private const string AccountNumber = "1027464105";

    [Fact]
    public async Task HandleAsync_ReturnsVerifiedProviderName()
    {
        var service = new FakeVietQrService(
            Bank(lookupSupported: true),
            VietQrAccountLookupResult.Success("TRAN DUY ANH"));
        var handler = new LookupVietQrAccountHandler(service);

        Result<LookupVietQrAccountHandler.Response> result = await handler.HandleAsync(BankBin, AccountNumber);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Verified);
        Assert.Equal("TRAN DUY ANH", result.Value.AccountName);
        Assert.Equal("VCB", result.Value.BankCode);
        Assert.Equal("Vietcombank", result.Value.BankName);
        Assert.Equal(1, service.LookupCallCount);
    }

    [Fact]
    public async Task HandleAsync_RejectsBankWithoutLookupSupport()
    {
        var service = new FakeVietQrService(
            Bank(lookupSupported: false),
            VietQrAccountLookupResult.Success("IGNORED"));
        var handler = new LookupVietQrAccountHandler(service);

        Result<LookupVietQrAccountHandler.Response> result = await handler.HandleAsync(BankBin, AccountNumber);

        Assert.False(result.IsSuccess);
        Assert.Equal("BankLookupUnsupported", result.ErrorCode);
        Assert.Equal(0, service.LookupCallCount);
    }

    [Theory]
    [InlineData("97043", AccountNumber, "InvalidBankBin")]
    [InlineData(BankBin, "123", "InvalidAccountNumber")]
    [InlineData(BankBin, "123ABC456", "InvalidAccountNumber")]
    public async Task HandleAsync_RejectsInvalidInput(
        string bankBin,
        string accountNumber,
        string expectedErrorCode)
    {
        var service = new FakeVietQrService(
            Bank(lookupSupported: true),
            VietQrAccountLookupResult.Success("IGNORED"));
        var handler = new LookupVietQrAccountHandler(service);

        Result<LookupVietQrAccountHandler.Response> result = await handler.HandleAsync(bankBin, accountNumber);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Equal(0, service.LookupCallCount);
    }

    [Fact]
    public async Task HandleAsync_MapsProviderRateLimit()
    {
        var service = new FakeVietQrService(
            Bank(lookupSupported: true),
            VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.RateLimited));
        var handler = new LookupVietQrAccountHandler(service);

        Result<LookupVietQrAccountHandler.Response> result = await handler.HandleAsync(BankBin, AccountNumber);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.TooManyRequests, result.ErrorType);
        Assert.Equal("AccountLookupRateLimited", result.ErrorCode);
    }

    private static VietQrBankInfo Bank(bool lookupSupported) =>
        new(1, "Vietcombank", "VCB", BankBin, "Vietcombank", null, true, lookupSupported);

    private sealed class FakeVietQrService(
        VietQrBankInfo bank,
        VietQrAccountLookupResult lookupResult) : IVietQrService
    {
        public int LookupCallCount { get; private set; }

        public string BuildPaymentQrImageUrl(
            string bankBin,
            string accountNumber,
            string accountName,
            decimal amount,
            string transferContent) => throw new NotSupportedException();

        public Task<IReadOnlyCollection<VietQrBankInfo>> GetSupportedBanksAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<VietQrBankInfo>>([bank]);

        public Task<VietQrAccountLookupResult> LookupAccountAsync(
            string bankBin,
            string accountNumber,
            CancellationToken cancellationToken = default)
        {
            LookupCallCount++;
            return Task.FromResult(lookupResult);
        }
    }
}
