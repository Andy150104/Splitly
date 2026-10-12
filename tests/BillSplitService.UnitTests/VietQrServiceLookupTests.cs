using System.Net;
using System.Text;
using BillSplitService.Infrastructure.VietQr;
using BillSplitService.Application.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.UnitTests;

public sealed class VietQrServiceLookupTests
{
    [Fact]
    public async Task LookupAccount_MissingCredentials_DoesNotReturnMockSuccess()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VietQr:AllowMockInDevelopment"] = "true"
        }).Build();
        var service = new VietQrService(new HttpClient(), config, cache);
        var result = await service.LookupAccountAsync("970436", "0123456789");
        Assert.False(result.IsSuccess);
        Assert.Null(result.AccountName);
        Assert.Equal(VietQrAccountLookupFailure.NotConfigured, result.Failure);
    }

    [Theory]
    [InlineData(200, "{\"code\":\"00\",\"data\":{\"accountName\":\"REAL HOLDER\"}}", true, VietQrAccountLookupFailure.None)]
    [InlineData(200, "{\"code\":\"00\",\"data\":{}}", false, VietQrAccountLookupFailure.Unavailable)]
    [InlineData(403, "{}", false, VietQrAccountLookupFailure.Unauthorized)]
    [InlineData(429, "{}", false, VietQrAccountLookupFailure.RateLimited)]
    [InlineData(200, "{\"code\":\"47\",\"desc\":\"Free plan unsupported\"}", false, VietQrAccountLookupFailure.PlanUnsupported)]
    [InlineData(500, "{}", false, VietQrAccountLookupFailure.Unavailable)]
    public async Task LookupAccount_ProviderResponse_RequiresRealName(int status, string body, bool success, VietQrAccountLookupFailure failure)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VietQr:ClientId"] = "test-client", ["VietQr:ApiKey"] = "test-key"
        }).Build();
        using var client = new HttpClient(new StubHandler(status, body)) { BaseAddress = new Uri("https://api.vietqr.io/") };
        var service = new VietQrService(client, config, cache);
        var result = await service.LookupAccountAsync("970436", "0123456789");
        Assert.Equal(success, result.IsSuccess);
        Assert.Equal(failure, result.Failure);
        Assert.Equal(success ? "REAL HOLDER" : null, result.AccountName);
    }

    [Theory]
    [InlineData(200, "{\"success\":true,\"data\":{\"ownerName\":\"REAL HOLDER\"}}", VietQrAccountLookupFailure.None)]
    [InlineData(200, "{\"success\":true,\"data\":{}}", VietQrAccountLookupFailure.Unavailable)]
    [InlineData(402, "{}", VietQrAccountLookupFailure.CreditExhausted)]
    [InlineData(422, "{}", VietQrAccountLookupFailure.AccountNotFound)]
    [InlineData(401, "{}", VietQrAccountLookupFailure.Unauthorized)]
    public async Task BankLookup_LiveRoute_MapsBankAndVerifiesProviderName(int status, string body, VietQrAccountLookupFailure failure)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BankAccountLookup:Provider"] = "BankLookup",
            ["BankLookup:ApiKey"] = "test-key", ["BankLookup:ApiSecret"] = "test-secret"
        }).Build();
        using var client = new HttpClient(new BankLookupHandler(status, body));
        var service = new VietQrService(client, config, cache);
        var result = await service.LookupAccountAsync("970436", "1027464105");
        Assert.Equal(failure, result.Failure);
        Assert.Equal(failure == VietQrAccountLookupFailure.None, result.IsSuccess);
        Assert.Equal(result.IsSuccess ? "REAL HOLDER" : null, result.AccountName);
    }

    [Fact]
    public async Task LookupAccount_DatabaseSettings_OverrideEnvironmentCredentials()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["BankLookup:ApiKey"] = "wrong-env-key", ["BankAccountLookup:Provider"] = "VietQr"
        }).Build();
        using var client = new HttpClient(new BankLookupHandler(200, "{\"success\":true,\"data\":{\"ownerName\":\"REAL HOLDER\"}}"));
        var service = new VietQrService(client, configuration, cache, new FakeConfigStore());
        var result = await service.LookupAccountAsync("970436", "1027464105");
        Assert.True(result.IsSuccess);
        Assert.Equal("REAL HOLDER", result.AccountName);
    }

    private sealed class FakeConfigStore : BillSplitService.Application.Abstractions.Services.IConfigStore
    {
        public Task<IReadOnlyDictionary<string,string>> GetLookupSettingsAsync(CancellationToken token = default) =>
            Task.FromResult<IReadOnlyDictionary<string,string>>(new Dictionary<string,string>
            {
                ["BankAccountLookup:Provider"] = "BankLookup", ["BankLookup:ApiKey"] = "test-key",
                ["BankLookup:ApiSecret"] = "test-secret", ["BankLookup:UserAgent"] = "BillSplitService/1.0"
            });
    }

    private sealed class BankLookupHandler(int status, string body) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("api.banklookup.net", request.RequestUri!.Host);
            Assert.Equal("test-key", request.Headers.GetValues("x-api-key").Single());
            Assert.Equal("test-secret", request.Headers.GetValues("x-api-secret").Single());
            if (request.Method == HttpMethod.Get)
            {
                Assert.Equal("/bank/list", request.RequestUri.AbsolutePath);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(
                    "{\"success\":true,\"data\":[{\"name\":\"Vietcombank\",\"code\":\"VCB\",\"bin\":970436,\"short_name\":\"VCB\",\"lookup_supported\":1}]}" ) };
            }
            Assert.Equal("/", request.RequestUri.AbsolutePath);
            using var payload = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Assert.Equal("VCB", payload.RootElement.GetProperty("bank").GetString());
            Assert.Equal("1027464105", payload.RootElement.GetProperty("account").GetString());
            return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) };
        }
    }

    private sealed class StubHandler(int status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage((HttpStatusCode)status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
    }
}
