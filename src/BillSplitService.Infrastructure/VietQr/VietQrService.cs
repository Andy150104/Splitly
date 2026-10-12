using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Infrastructure.VietQr;

internal sealed class VietQrService(
    HttpClient httpClient,
    IConfiguration configuration,
    IMemoryCache memoryCache,
    IConfigStore? configStore = null) : IVietQrService
{
    private const string DefaultImageBaseUrl = "https://img.vietqr.io/image";
    private IReadOnlyDictionary<string, string>? lookupSettings;
    private string? LookupSetting(string key) => configStore is null ? configuration[key] :
        lookupSettings is not null && lookupSettings.TryGetValue(key, out var value) ? value : null;
    private async Task LoadLookupSettingsAsync(CancellationToken cancellationToken)
    {
        if (configStore is not null)
            lookupSettings = await configStore.GetLookupSettingsAsync(cancellationToken);
    }

    private bool UseBankLookup => string.Equals(LookupSetting("BankAccountLookup:Provider"), "BankLookup", StringComparison.OrdinalIgnoreCase);

    private const string BankDirectoryCacheKey = "VietQr:BankDirectory:v2";

    public string BuildPaymentQrImageUrl(
        string bankBin,
        string accountNumber,
        string accountName,
        decimal amount,
        string transferContent)
    {
        if (amount <= 0 || amount != decimal.Truncate(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "VietQR VND amount must be a positive whole number.");
        }

        string imageBaseUrl = configuration["VietQr:ImageBaseUrl"]?.TrimEnd('/') ?? DefaultImageBaseUrl;
        string template = configuration["VietQr:Template"]?.Trim() ?? "compact2";
        string normalizedAccountNumber = accountNumber.Trim().Replace(" ", string.Empty);
        string normalizedContent = NormalizeTransferContent(transferContent);

        return $"{imageBaseUrl}/{Uri.EscapeDataString(bankBin.Trim())}-{Uri.EscapeDataString(normalizedAccountNumber)}-{Uri.EscapeDataString(template)}.png" +
               $"?amount={decimal.Truncate(amount):0}" +
               $"&addInfo={Uri.EscapeDataString(normalizedContent)}" +
               $"&accountName={Uri.EscapeDataString(accountName.Trim())}";
    }

    public async Task<IReadOnlyCollection<VietQrBankInfo>> GetSupportedBanksAsync(
        CancellationToken cancellationToken = default)
    {
        await LoadLookupSettingsAsync(cancellationToken);
        if (UseBankLookup) return await GetBankLookupBanksAsync(cancellationToken);

        if (memoryCache.TryGetValue(BankDirectoryCacheKey, out IReadOnlyCollection<VietQrBankInfo>? cachedBanks) &&
            cachedBanks is not null)
        {
            return cachedBanks;
        }

        BankListResponse? response = await httpClient.GetFromJsonAsync<BankListResponse>("v2/banks", cancellationToken);
        if (response?.Code != "00" || response.Data is null)
        {
            throw new InvalidOperationException("VietQR bank directory returned an unsuccessful response.");
        }

        IReadOnlyCollection<VietQrBankInfo> banks = response.Data
            .Where(item => !string.IsNullOrWhiteSpace(item.Bin) && !string.IsNullOrWhiteSpace(item.Name))
            .Select(item => new VietQrBankInfo(
                item.Id,
                item.Name!,
                item.Code ?? string.Empty,
                item.Bin!,
                item.ShortName ?? item.Code ?? item.Name!,
                item.Logo,
                item.TransferSupported != 0,
                item.LookupSupported != 0))
            .OrderBy(item => item.ShortName)
            .ToArray();

        memoryCache.Set(
            BankDirectoryCacheKey,
            banks,
            TimeSpan.FromHours(24));

        return banks;
    }

    public async Task<VietQrAccountLookupResult> LookupAccountAsync(
        string bankBin,
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        await LoadLookupSettingsAsync(cancellationToken);
        if (UseBankLookup) return await LookupWithBankLookupAsync(bankBin, accountNumber, cancellationToken);

        string clientId = LookupSetting("VietQr:ClientId")?.Trim() ?? string.Empty;
        string apiKey = LookupSetting("VietQr:ApiKey")?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(apiKey))
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "v2/lookup")
            {
                Content = JsonContent.Create(new LookupRequest(int.Parse(bankBin), accountNumber))
            };
            request.Headers.TryAddWithoutValidation("x-client-id", clientId);
            request.Headers.TryAddWithoutValidation("x-api-key", apiKey);

            try
            {
                using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.RateLimited);
                }

                if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                {
                    return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unauthorized);
                }

                if (response.IsSuccessStatusCode)
                {
                    LookupResponse? payload = await response.Content.ReadFromJsonAsync<LookupResponse>(cancellationToken);
                    if (payload?.Code == "00" && !string.IsNullOrWhiteSpace(payload.Data?.AccountName))
                    {
                        return VietQrAccountLookupResult.Success(payload.Data.AccountName.Trim());
                    }

                    if (payload?.Code == "47")
                    {
                        return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.PlanUnsupported);
                    }

                    if (payload?.Code == "01" || payload?.Code == "04")
                    {
                        return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.AccountNotFound, payload.Description);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException)
            {
                // Fall through
            }
        }

        return VietQrAccountLookupResult.Failed(
            string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(apiKey)
                ? VietQrAccountLookupFailure.NotConfigured
                : VietQrAccountLookupFailure.Unavailable);
    }

    private async Task<IReadOnlyCollection<VietQrBankInfo>> GetBankLookupBanksAsync(CancellationToken cancellationToken)
    {
        const string cacheKey = "BankLookup:Banks";
        if (memoryCache.TryGetValue(cacheKey, out IReadOnlyCollection<VietQrBankInfo>? cached) && cached is not null)
            return cached;
        using var request = CreateBankLookupRequest(HttpMethod.Get, "https://api.banklookup.net/bank/list");
        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True ||
            !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("BankLookup bank directory returned an unsuccessful response.");
        IReadOnlyCollection<VietQrBankInfo> banks = data.EnumerateArray().Select((bank, index) =>
            new VietQrBankInfo(index + 1, bank.GetProperty("name").GetString() ?? string.Empty,
                bank.GetProperty("code").GetString() ?? string.Empty, bank.GetProperty("bin").ToString(),
                bank.GetProperty("short_name").GetString() ?? string.Empty,
                bank.TryGetProperty("logo_url", out var logo) ? logo.GetString() : null,
                true, bank.TryGetProperty("lookup_supported", out var supported) && supported.ToString() == "1"))
            .OrderBy(bank => bank.ShortName).ToArray();
        memoryCache.Set(cacheKey, banks, TimeSpan.FromHours(1));
        return banks;
    }

    private HttpRequestMessage CreateBankLookupRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.UserAgent.ParseAdd(LookupSetting("BankLookup:UserAgent") ?? "Mozilla/5.0 (compatible; BillSplitService/1.0)");
        request.Headers.TryAddWithoutValidation("x-api-key", LookupSetting("BankLookup:ApiKey")?.Trim());
        request.Headers.TryAddWithoutValidation("x-api-secret", LookupSetting("BankLookup:ApiSecret")?.Trim());
        return request;
    }

    private async Task<VietQrAccountLookupResult> LookupWithBankLookupAsync(string bankBin, string accountNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(LookupSetting("BankLookup:ApiKey")) ||
            string.IsNullOrWhiteSpace(LookupSetting("BankLookup:ApiSecret")))
            return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.NotConfigured);
        try
        {
            var banks = await GetBankLookupBanksAsync(cancellationToken);
            var bank = banks.SingleOrDefault(bank => bank.Bin == bankBin);
            if (bank is null || !bank.LookupSupported)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unavailable);
            using var request = CreateBankLookupRequest(HttpMethod.Post, "https://api.banklookup.net");
            request.Content = JsonContent.Create(new { bank = bank.Code, account = accountNumber });
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.RateLimited);
            if (response.StatusCode == System.Net.HttpStatusCode.PaymentRequired)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.CreditExhausted);
            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unauthorized);
            if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.AccountNotFound);
            if (!response.IsSuccessStatusCode)
                return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unavailable);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var root = document.RootElement;
            if (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.True &&
                root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object &&
                data.TryGetProperty("ownerName", out var name) && name.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(name.GetString()))
                return VietQrAccountLookupResult.Success(name.GetString()!.Trim());
            return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unavailable);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            return VietQrAccountLookupResult.Failed(VietQrAccountLookupFailure.Unavailable);
        }
    }

    private static string NormalizeTransferContent(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        string normalized = new(value
            .Trim()
            .ToUpperInvariant()
            .Where(character => char.IsLetterOrDigit(character) || character == ' ')
            .ToArray());

        if (normalized.Length > 50)
        {
            normalized = normalized[..50];
        }

        return normalized;
    }

    private sealed record BankListResponse(
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("desc")] string? Description,
        [property: JsonPropertyName("data")] IReadOnlyCollection<BankItem>? Data);

    private sealed record BankItem(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("bin")] string? Bin,
        [property: JsonPropertyName("shortName")] string? ShortName,
        [property: JsonPropertyName("logo")] string? Logo,
        [property: JsonPropertyName("transferSupported")] int TransferSupported,
        [property: JsonPropertyName("lookupSupported")] int LookupSupported);

    private sealed record LookupRequest(
        [property: JsonPropertyName("bin")] int BankBin,
        [property: JsonPropertyName("accountNumber")] string AccountNumber);

    private sealed record LookupResponse(
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("desc")] string? Description,
        [property: JsonPropertyName("data")] LookupData? Data);

    private sealed record LookupData(
        [property: JsonPropertyName("accountName")] string? AccountName);
}
