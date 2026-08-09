using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Infrastructure.VietQr;

internal sealed class VietQrService(HttpClient httpClient, IConfiguration configuration) : IVietQrService
{
    private const string DefaultImageBaseUrl = "https://img.vietqr.io/image";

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
        BankListResponse? response = await httpClient.GetFromJsonAsync<BankListResponse>("v2/banks", cancellationToken);
        if (response?.Code != "00" || response.Data is null)
        {
            throw new InvalidOperationException("VietQR bank directory returned an unsuccessful response.");
        }

        return response.Data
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
}
