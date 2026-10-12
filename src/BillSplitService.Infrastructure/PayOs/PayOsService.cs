using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BillSplitService.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BillSplitService.Infrastructure.PayOs;

internal sealed class PayOsService : IPayOsService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PayOsService> _logger;
    private readonly string _clientId;
    private readonly string _apiKey;
    private readonly string _checksumKey;
    private readonly string _payoutClientId;
    private readonly string _payoutApiKey;
    private readonly string _payoutChecksumKey;
    private readonly string _baseUrl;

    public PayOsService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<PayOsService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _clientId = configuration["PayOS:ClientId"] ?? string.Empty;
        _apiKey = configuration["PayOS:ApiKey"] ?? string.Empty;
        _checksumKey = configuration["PayOS:ChecksumKey"] ?? string.Empty;
        _payoutClientId = configuration["PayOS:PayoutClientId"] ?? string.Empty;
        _payoutApiKey = configuration["PayOS:PayoutApiKey"] ?? string.Empty;
        _payoutChecksumKey = configuration["PayOS:PayoutChecksumKey"] ?? string.Empty;
        _baseUrl = (configuration["PayOS:BaseUrl"] ?? "https://api-merchant.payos.vn").TrimEnd('/');

        if (_httpClient.BaseAddress is null && !string.IsNullOrWhiteSpace(_baseUrl))
        {
            _httpClient.BaseAddress = new Uri(_baseUrl);
        }
    }

    public async Task<PayOsCreatePaymentResponse> CreatePaymentLinkAsync(
        PayOsCreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCollectionCredentials();

        string signature = CreatePaymentLinkSignature(
            request.Amount,
            request.CancelUrl,
            request.Description,
            request.OrderCode,
            request.ReturnUrl,
            _checksumKey);

        var payload = new
        {
            orderCode = request.OrderCode,
            amount = checked((long)request.Amount),
            description = request.Description,
            returnUrl = request.ReturnUrl,
            cancelUrl = request.CancelUrl,
            signature
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v2/payment-requests");
        AddAuthenticationHeaders(httpRequest);
        httpRequest.Content = JsonContent.Create(payload);

        using HttpResponseMessage httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
        string responseContent = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!httpResponse.IsSuccessStatusCode)
        {
            _logger.LogError(
                "PayOS payment link creation failed with HTTP {StatusCode}",
                httpResponse.StatusCode);
            throw new InvalidOperationException($"PayOS payment link creation failed with status {httpResponse.StatusCode}");
        }

        using JsonDocument doc = JsonDocument.Parse(responseContent);
        JsonElement root = doc.RootElement;
        string code = root.GetProperty("code").GetString() ?? string.Empty;

        if (code != "00")
        {
            string desc = root.TryGetProperty("desc", out JsonElement descElem)
                ? descElem.GetString() ?? string.Empty
                : "Unknown error";
            _logger.LogError("PayOS API returned non-zero code {Code}: {Desc}", code, desc);
            throw new InvalidOperationException($"PayOS error: {desc}");
        }

        JsonElement data = root.GetProperty("data");
        string checkoutUrl = data.GetProperty("checkoutUrl").GetString() ?? string.Empty;
        string qrCode = data.GetProperty("qrCode").GetString() ?? string.Empty;
        string status = data.TryGetProperty("status", out JsonElement statusElem)
            ? statusElem.GetString() ?? "PENDING"
            : "PENDING";
        string bankBin = data.GetProperty("bin").GetString() ?? string.Empty;
        string accountNumber = data.GetProperty("accountNumber").GetString() ?? string.Empty;
        string accountName = data.GetProperty("accountName").GetString() ?? string.Empty;
        decimal amount = data.GetProperty("amount").GetDecimal();
        string description = data.GetProperty("description").GetString() ?? request.Description;

        return new PayOsCreatePaymentResponse(
            request.OrderCode,
            checkoutUrl,
            qrCode,
            status,
            bankBin,
            accountNumber,
            accountName,
            amount,
            description);
    }

    public bool VerifyWebhookSignature(string rawBody, string signature)
    {
        if (string.IsNullOrWhiteSpace(rawBody) ||
            string.IsNullOrWhiteSpace(signature) ||
            string.IsNullOrWhiteSpace(_checksumKey))
        {
            return false;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("data", out JsonElement dataElem))
            {
                return false;
            }

            string computedDataSignature = ComputePaymentDataSignature(dataElem, _checksumKey);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(computedDataSignature.ToLowerInvariant()),
                Encoding.ASCII.GetBytes(signature.Trim().ToLowerInvariant()));
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to verify PayOS webhook signature");
            return false;
        }
    }

    public PayOsWebhookData? ParseWebhookData(string rawBody)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(rawBody);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("data", out JsonElement dataElem))
            {
                return null;
            }

            long orderCode = dataElem.GetProperty("orderCode").GetInt64();
            decimal amount = dataElem.GetProperty("amount").GetDecimal();
            string currency = dataElem.TryGetProperty("currency", out JsonElement currencyElem)
                ? currencyElem.GetString() ?? string.Empty
                : string.Empty;
            string description = dataElem.TryGetProperty("description", out JsonElement descriptionElem)
                ? descriptionElem.GetString() ?? string.Empty
                : string.Empty;
            string reference = dataElem.TryGetProperty("reference", out JsonElement referenceElem)
                ? referenceElem.GetString() ?? string.Empty
                : string.Empty;
            string rootCode = root.TryGetProperty("code", out JsonElement rootCodeElem)
                ? rootCodeElem.GetString() ?? string.Empty
                : string.Empty;
            string dataCode = dataElem.TryGetProperty("code", out JsonElement dataCodeElem)
                ? dataCodeElem.GetString() ?? rootCode
                : rootCode;
            string? transactionDateTime = dataElem.TryGetProperty("transactionDateTime", out JsonElement transactionElem)
                ? transactionElem.GetString()
                : null;
            string? paymentLinkId = dataElem.TryGetProperty("paymentLinkId", out JsonElement paymentLinkElem)
                ? paymentLinkElem.GetString()
                : null;

            return new PayOsWebhookData(
                orderCode,
                amount,
                currency.Trim().ToUpperInvariant(),
                description,
                reference,
                dataCode,
                transactionDateTime,
                paymentLinkId);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error parsing PayOS webhook data");
            return null;
        }
    }

    public async Task<PayOsCreatePayoutResponse> CreatePayoutAsync(
        PayOsCreatePayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsurePayoutCredentials();

        if (!Guid.TryParseExact(request.IdempotencyKey, "D", out _))
        {
            _logger.LogError(
                "Invalid PayOS payout idempotency key format. Expected canonical UUID but received {IdempotencyKey}",
                request.IdempotencyKey);
            return new PayOsCreatePayoutResponse(
                string.Empty,
                "FAILED",
                "InvalidIdempotencyKey",
                "PayOS payout idempotency key must be a canonical UUID.");
        }

        if (request.Amount <= 0 ||
            request.Amount > long.MaxValue ||
            decimal.Truncate(request.Amount) != request.Amount)
        {
            return new PayOsCreatePayoutResponse(
                string.Empty,
                "FAILED",
                "InvalidAmount",
                "PayOS payout amount must be a positive whole-number VND amount.");
        }

        string bankBin = request.BankBin.Trim();
        if (bankBin.Length != 6 || bankBin.Any(character => !char.IsAsciiDigit(character)))
        {
            return new PayOsCreatePayoutResponse(
                string.Empty,
                "FAILED",
                "InvalidBankBin",
                "PayOS payout bank BIN must contain exactly 6 digits.");
        }

        string accountNumber = new(request.AccountNumber.Where(character => !char.IsWhiteSpace(character)).ToArray());
        if (string.IsNullOrWhiteSpace(accountNumber) ||
            accountNumber.Any(character => !char.IsAsciiDigit(character)))
        {
            return new PayOsCreatePayoutResponse(
                string.Empty,
                "FAILED",
                "InvalidAccountNumber",
                "PayOS payout destination account number must contain digits only.");
        }

        // payOS payout descriptions are limited to 25 characters. Keep the provider-facing
        // value deterministic so a business description cannot make the transfer fail after
        // the payment has already been collected.
        string description = NormalizePayoutDescription(request.Description);
        string referenceId = $"payout_{Guid.ParseExact(request.IdempotencyKey, "D"):N}";
        var payload = new
        {
            referenceId,
            amount = checked((long)request.Amount),
            description,
            toBin = bankBin,
            toAccountNumber = accountNumber,
            validateDestination = true
        };

        string signature = CreatePayoutSignature(payload, _payoutChecksumKey);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/payouts");
        AddPayoutAuthenticationHeaders(httpRequest);
        httpRequest.Headers.Add("x-idempotency-key", request.IdempotencyKey);
        httpRequest.Headers.Add("x-signature", signature);
        httpRequest.Content = JsonContent.Create(payload);

        try
        {
            using HttpResponseMessage httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
            string responseContent = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
            {
                (string errorCode, string errorMessage) = ParsePayOsErrorResponse(
                    responseContent,
                    $"HTTP_{(int)httpResponse.StatusCode}",
                    "PayOS payout request was rejected.");
                _logger.LogWarning(
                    "PayOS payout returned HTTP {StatusCode}. Code={ErrorCode}, Desc={ErrorMessage}",
                    httpResponse.StatusCode,
                    errorCode,
                    errorMessage);
                return new PayOsCreatePayoutResponse(
                    string.Empty,
                    "FAILED",
                    errorCode,
                    errorMessage);
            }

            using JsonDocument doc = JsonDocument.Parse(responseContent);
            JsonElement root = doc.RootElement;
            string code = root.TryGetProperty("code", out JsonElement codeElem)
                ? codeElem.GetString() ?? string.Empty
                : string.Empty;
            string desc = root.TryGetProperty("desc", out JsonElement descElem)
                ? descElem.GetString() ?? string.Empty
                : string.Empty;

            if (code != "00" || !root.TryGetProperty("data", out JsonElement data))
            {
                return new PayOsCreatePayoutResponse(string.Empty, "FAILED", code, desc);
            }

            string payoutId = data.TryGetProperty("id", out JsonElement idElem)
                ? idElem.GetString() ?? string.Empty
                : string.Empty;
            string status = ResolvePayoutStatus(data);

            return new PayOsCreatePayoutResponse(payoutId, status, null, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Exception during PayOS payout execution");
            return new PayOsCreatePayoutResponse(string.Empty, "FAILED", "TransportError", exception.Message);
        }
    }

    public async Task<PayOsPayoutStatusResponse> GetPayoutAsync(
        string payoutId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payoutId);
        EnsurePayoutCredentials();

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/v1/payouts/{Uri.EscapeDataString(payoutId)}");
        AddPayoutAuthenticationHeaders(httpRequest);

        try
        {
            using HttpResponseMessage httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
            string responseContent = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

            if (!httpResponse.IsSuccessStatusCode)
            {
                return new PayOsPayoutStatusResponse(
                    payoutId,
                    "FAILED",
                    $"HTTP_{(int)httpResponse.StatusCode}",
                    "PayOS payout status request was rejected.");
            }

            using JsonDocument doc = JsonDocument.Parse(responseContent);
            JsonElement root = doc.RootElement;
            string code = root.TryGetProperty("code", out JsonElement codeElem)
                ? codeElem.GetString() ?? string.Empty
                : string.Empty;
            string desc = root.TryGetProperty("desc", out JsonElement descElem)
                ? descElem.GetString() ?? string.Empty
                : string.Empty;

            if (code != "00" || !root.TryGetProperty("data", out JsonElement data))
            {
                return new PayOsPayoutStatusResponse(payoutId, "FAILED", code, desc);
            }

            string status = ResolvePayoutStatus(data);

            string? transactionErrorCode = null;
            string? transactionErrorMessage = null;
            if (data.TryGetProperty("transactions", out JsonElement transactions) &&
                transactions.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement transaction in transactions.EnumerateArray())
                {
                    if (transaction.TryGetProperty("errorCode", out JsonElement errorCodeElem) &&
                        errorCodeElem.ValueKind == JsonValueKind.String)
                    {
                        transactionErrorCode ??= errorCodeElem.GetString();
                    }

                    if (transaction.TryGetProperty("errorMessage", out JsonElement errorMessageElem) &&
                        errorMessageElem.ValueKind == JsonValueKind.String)
                    {
                        transactionErrorMessage ??= errorMessageElem.GetString();
                    }
                }
            }

            return new PayOsPayoutStatusResponse(
                payoutId,
                status,
                transactionErrorCode,
                transactionErrorMessage);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Exception while reading PayOS payout status");
            return new PayOsPayoutStatusResponse(payoutId, "FAILED", "TransportError", exception.Message);
        }
    }

    public Task<PayOsAccountLookupResult> LookupAccountAsync(
        string bankBin,
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        // PayOS Payout API (POST /v1/payouts) performs an actual money transfer.
        // It should NOT be called to lookup account names to prevent accidental money transfer out of merchant balance.
        return Task.FromResult(new PayOsAccountLookupResult(
            false,
            null,
            "LookupUnsupported",
            "PayOS does not provide a standalone bank account lookup endpoint without executing a payout transfer."));
    }

    private static string ResolvePayoutStatus(JsonElement data)
    {
        string approvalState = data.TryGetProperty("approvalState", out JsonElement approvalStateElement)
            ? approvalStateElement.GetString() ?? "PROCESSING"
            : "PROCESSING";

        if (!data.TryGetProperty("transactions", out JsonElement transactions) ||
            transactions.ValueKind != JsonValueKind.Array)
        {
            return approvalState;
        }

        string[] states = transactions.EnumerateArray()
            .Select(transaction => transaction.TryGetProperty("state", out JsonElement stateElement)
                ? stateElement.GetString() ?? string.Empty
                : string.Empty)
            .Where(state => !string.IsNullOrWhiteSpace(state))
            .ToArray();

        if (states.Any(state =>
                state.Equals("FAILED", StringComparison.OrdinalIgnoreCase) ||
                state.Equals("REJECTED", StringComparison.OrdinalIgnoreCase) ||
                state.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase)))
        {
            return "FAILED";
        }

        if (states.Length > 0 && states.All(state => state.Equals("SUCCEEDED", StringComparison.OrdinalIgnoreCase)))
        {
            return "SUCCEEDED";
        }

        if (states.Any(state =>
                state.Equals("PROCESSING", StringComparison.OrdinalIgnoreCase) ||
                state.Equals("PENDING", StringComparison.OrdinalIgnoreCase)))
        {
            return "PROCESSING";
        }

        return approvalState;
    }

    private static string NormalizePayoutDescription(string? description)
    {
        const int maxLength = 25;
        const string fallback = "Splitly payout";

        string normalized = string.IsNullOrWhiteSpace(description)
            ? fallback
            : description.Trim();

        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength];
    }

    private static (string Code, string Message) ParsePayOsErrorResponse(
        string responseContent,
        string fallbackCode,
        string fallbackMessage)
    {
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            return (fallbackCode, fallbackMessage);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(responseContent);
            JsonElement root = document.RootElement;
            string code = root.TryGetProperty("code", out JsonElement codeElement)
                ? codeElement.GetString() ?? fallbackCode
                : fallbackCode;
            string message = root.TryGetProperty("desc", out JsonElement descElement)
                ? descElement.GetString() ?? fallbackMessage
                : fallbackMessage;

            return (
                string.IsNullOrWhiteSpace(code) ? fallbackCode : code,
                string.IsNullOrWhiteSpace(message) ? fallbackMessage : message);
        }
        catch (JsonException)
        {
            return (fallbackCode, fallbackMessage);
        }
    }

    private void AddAuthenticationHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("x-client-id", _clientId);
        request.Headers.Add("x-api-key", _apiKey);
    }

    private void EnsureCollectionCredentials()
    {
        if (string.IsNullOrWhiteSpace(_clientId) ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            string.IsNullOrWhiteSpace(_checksumKey))
        {
            throw new InvalidOperationException("PayOS collection credentials are not configured.");
        }
    }

    private void AddPayoutAuthenticationHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("x-client-id", _payoutClientId);
        request.Headers.Add("x-api-key", _payoutApiKey);
    }

    private void EnsurePayoutCredentials()
    {
        if (string.IsNullOrWhiteSpace(_payoutClientId) ||
            string.IsNullOrWhiteSpace(_payoutApiKey) ||
            string.IsNullOrWhiteSpace(_payoutChecksumKey))
        {
            throw new InvalidOperationException("PayOS payout credentials are not configured.");
        }
    }

    private static string CreatePaymentLinkSignature(
        decimal amount,
        string cancelUrl,
        string description,
        long orderCode,
        string returnUrl,
        string checksumKey)
    {
        string data = $"amount={checked((long)amount)}&cancelUrl={cancelUrl}&description={description}&orderCode={orderCode}&returnUrl={returnUrl}";
        return HmacSha256(data, checksumKey);
    }

    private static string ComputePaymentDataSignature(JsonElement dataElem, string checksumKey)
    {
        var dictionary = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty prop in dataElem.EnumerateObject())
        {
            string value = prop.Value.ValueKind switch
            {
                JsonValueKind.Null => string.Empty,
                JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                _ => prop.Value.GetRawText()
            };
            dictionary[prop.Name] = value;
        }

        string rawString = string.Join("&", dictionary.Select(pair => $"{pair.Key}={pair.Value}"));
        return HmacSha256(rawString, checksumKey);
    }

    private static string CreatePayoutSignature<T>(T payload, string checksumKey)
    {
        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var dictionary = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            string value = property.Value.ValueKind switch
            {
                JsonValueKind.Null => string.Empty,
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.Array or JsonValueKind.Object => property.Value.GetRawText(),
                _ => property.Value.GetRawText()
            };

            dictionary[property.Name] = value;
        }

        string queryString = string.Join(
            "&",
            dictionary.Select(pair =>
                $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        return HmacSha256(queryString, checksumKey);
    }

    private static string HmacSha256(string data, string key)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] dataBytes = Encoding.UTF8.GetBytes(data);
        using var hmac = new HMACSHA256(keyBytes);
        byte[] hash = hmac.ComputeHash(dataBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
