using System.Text.Json;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Webhooks.ProcessPayOsPaymentWebhook;

public sealed class ProcessPayOsPaymentWebhookHandler(
    IPayOsService payOsService,
    IWebhookInboxRepository webhookInboxRepository,
    IPaymentOrderRepository paymentOrderRepository,
    IBillRepository billRepository,
    IOutboxMessageRepository outboxMessageRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        string rawBody,
        string signature,
        CancellationToken cancellationToken = default)
    {
        if (!payOsService.VerifyWebhookSignature(rawBody, signature))
        {
            return Result<bool>.Failure(
                ResultErrorType.Validation,
                "InvalidSignature",
                "PayOS webhook signature verification failed.");
        }

        PayOsWebhookData? webhookData = payOsService.ParseWebhookData(rawBody);
        if (webhookData is null || string.IsNullOrWhiteSpace(webhookData.Code) || webhookData.Code != "00")
        {
            // Payment was not successful or unparseable; ACK without processing
            return Result<bool>.Success(true);
        }

        string eventId = $"payos_{webhookData.OrderCode}_{webhookData.Reference}";
        if (await webhookInboxRepository.ExistsAsync("PayOS", eventId, cancellationToken))
        {
            // Already processed idempotently
            return Result<bool>.Success(true);
        }

        PaymentOrder? paymentOrder = await paymentOrderRepository.GetByProviderOrderIdAsync(
            "PayOS",
            webhookData.OrderCode.ToString(),
            forUpdate: true,
            cancellationToken: cancellationToken);

        if (paymentOrder is null)
        {
            // Payment order was not found (e.g., PayOS test ping with orderCode 123). ACK success to allow PayOS Webhook URL verification.
            return Result<bool>.Success(true);
        }

        if (paymentOrder.Amount != webhookData.Amount)
        {
            return Result<bool>.Failure(
                ResultErrorType.Conflict,
                "AmountMismatch",
                $"Payment amount {webhookData.Amount} does not match order amount {paymentOrder.Amount}.");
        }

        Bill? bill = await billRepository.GetWithSplitsByIdAsync(paymentOrder.BillId, cancellationToken);
        if (bill is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        BillSplit? split = bill.Splits.SingleOrDefault(item => item.Id == paymentOrder.BillSplitId);
        if (split is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "BillSplitNotFound", "Bill split was not found.");
        }

        DateTimeOffset now = clock.UtcNow;

        // ACID Transaction Execution
        paymentOrder.MarkCollected(now);
        split.RecordPayment(webhookData.Amount, split.MemberId, note: "PayOS Collection", method: "PayOS", paidAtUtc: now);
        bill.RefreshPaymentStatus(now);

        await webhookInboxRepository.AddAsync(new WebhookInbox("PayOS", eventId, now), cancellationToken);

        string outboxPayload = JsonSerializer.Serialize(new
        {
            PaymentOrderId = paymentOrder.Id,
            BeneficiaryMemberId = paymentOrder.BeneficiaryMemberId,
            Amount = paymentOrder.Amount,
            BankBin = paymentOrder.BeneficiaryBankBin,
            BankCode = paymentOrder.BeneficiaryBankCode,
            AccountNumber = paymentOrder.BeneficiaryAccountNumber,
            AccountHolderName = paymentOrder.BeneficiaryAccountHolderName
        });

        await outboxMessageRepository.AddAsync(
            new OutboxMessage("InitiatePayout", outboxPayload, now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
