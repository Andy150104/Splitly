namespace BillSplitService.Application.Abstractions.Services;

public interface IPayOsService
{
    Task<PayOsCreatePaymentResponse> CreatePaymentLinkAsync(
        PayOsCreatePaymentRequest request,
        CancellationToken cancellationToken = default);

    bool VerifyWebhookSignature(string rawBody, string signature);

    PayOsWebhookData? ParseWebhookData(string rawBody);

    Task<PayOsCreatePayoutResponse> CreatePayoutAsync(
        PayOsCreatePayoutRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record PayOsCreatePaymentRequest(
    long OrderCode,
    decimal Amount,
    string Description,
    string ReturnUrl,
    string CancelUrl);

public sealed record PayOsCreatePaymentResponse(
    long OrderCode,
    string PaymentUrl,
    string QrCode,
    string Status);

public sealed record PayOsWebhookData(
    long OrderCode,
    decimal Amount,
    string Description,
    string Reference,
    string Code,
    string? TransactionId);

public sealed record PayOsCreatePayoutRequest(
    string IdempotencyKey,
    decimal Amount,
    string BankBin,
    string AccountNumber,
    string AccountHolderName,
    string Description);

public sealed record PayOsCreatePayoutResponse(
    string PayoutId,
    string Status,
    string? ErrorCode,
    string? ErrorMessage);
