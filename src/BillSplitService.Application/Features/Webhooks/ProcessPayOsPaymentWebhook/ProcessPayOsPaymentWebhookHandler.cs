using System.Text.Json;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Events;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Webhooks.ProcessPayOsPaymentWebhook;

public sealed class ProcessPayOsPaymentWebhookHandler(
    IPayOsService payOsService,
    IWebhookInboxRepository webhookInboxRepository,
    IPaymentOrderRepository paymentOrderRepository,
    IBillRepository billRepository,
    IOutboxMessageRepository outboxMessageRepository,
    IRepository<EmailJob> emailJobRepository,
    IUnitOfWork unitOfWork,
    IClock clock,
    IMessageBus messageBus)
{
    public async Task<Result<bool>> HandleAsync(
        string rawBody,
        string signature,
        CancellationToken cancellationToken = default)
    {
        // Boundary verification must happen before any state mutation.
        if (!payOsService.VerifyWebhookSignature(rawBody, signature))
        {
            return Result<bool>.Failure(
                ResultErrorType.Validation,
                "InvalidSignature",
                "PayOS webhook signature verification failed.");
        }

        PayOsWebhookData? webhookData = payOsService.ParseWebhookData(rawBody);
        if (webhookData is null || !string.Equals(webhookData.Code, "00", StringComparison.Ordinal))
        {
            // PayOS can send non-success notifications/test payloads. They do not represent
            // collected money, so acknowledge without touching financial state.
            return Result<bool>.Success(true);
        }

        string providerReference = !string.IsNullOrWhiteSpace(webhookData.Reference)
            ? webhookData.Reference
            : !string.IsNullOrWhiteSpace(webhookData.PaymentLinkId)
                ? webhookData.PaymentLinkId
                : webhookData.OrderCode.ToString();
        string eventId = $"payos_{webhookData.OrderCode}_{providerReference}";

        return await unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                // Inbox idempotency, PaymentOrder transition, split payment, bill status,
                // payment confirmation email, and payout outbox are committed together.
                if (await webhookInboxRepository.ExistsAsync("PayOS", eventId, token))
                {
                    return Result<bool>.Success(true);
                }

                PaymentOrder? paymentOrder = await paymentOrderRepository.GetByProviderOrderIdAsync(
                    "PayOS",
                    webhookData.OrderCode.ToString(),
                    forUpdate: true,
                    cancellationToken: token);

                if (paymentOrder is null)
                {
                    // PayOS webhook URL verification can use a sample order unknown to Splitly.
                    return Result<bool>.Success(true);
                }

                if (paymentOrder.Amount != webhookData.Amount)
                {
                    return Result<bool>.Failure(
                        ResultErrorType.Conflict,
                        "AmountMismatch",
                        $"Payment amount {webhookData.Amount} does not match order amount {paymentOrder.Amount}.");
                }

                if (!string.Equals(paymentOrder.Currency, webhookData.Currency, StringComparison.OrdinalIgnoreCase))
                {
                    return Result<bool>.Failure(
                        ResultErrorType.Conflict,
                        "CurrencyMismatch",
                        $"Payment currency {webhookData.Currency} does not match order currency {paymentOrder.Currency}.");
                }

                DateTimeOffset now = clock.UtcNow;

                if (paymentOrder.Status == PaymentOrderStatus.Collected)
                {
                    // Same provider order may be delivered again with another transport-level
                    // reference. Record the inbox event, but never create a second Payment/Payout.
                    await webhookInboxRepository.AddAsync(new WebhookInbox("PayOS", eventId, now), token);
                    return Result<bool>.Success(true);
                }

                if (paymentOrder.Status != PaymentOrderStatus.Pending)
                {
                    return Result<bool>.Failure(
                        ResultErrorType.Conflict,
                        "PaymentOrderNotCollectible",
                        $"Payment order is {paymentOrder.Status} and cannot be collected.");
                }

                Bill? bill = await billRepository.GetWithSplitsByIdAsync(paymentOrder.BillId, token);
                if (bill is null)
                {
                    return Result<bool>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
                }

                BillSplit? split = bill.Splits.SingleOrDefault(item => item.Id == paymentOrder.BillSplitId);
                if (split is null)
                {
                    return Result<bool>.Failure(ResultErrorType.NotFound, "BillSplitNotFound", "Bill split was not found.");
                }

                if (split.RemainingAmount < webhookData.Amount)
                {
                    return Result<bool>.Failure(
                        ResultErrorType.Conflict,
                        "PaymentExceedsOutstandingAmount",
                        "The verified PayOS payment is greater than the split's remaining amount and requires review.");
                }

                paymentOrder.MarkCollected(now);
                Payment payment = split.RecordPayment(
                    webhookData.Amount,
                    split.MemberId,
                    note: $"PayOS collection {providerReference}",
                    method: "PayOS",
                    paidAtUtc: now);
                bill.RefreshPaymentStatus(now);

                await webhookInboxRepository.AddAsync(new WebhookInbox("PayOS", eventId, now), token);
                await emailJobRepository.AddAsync(
                    new EmailJob(split.EmailSnapshot, EmailJobType.PaymentConfirmation, nameof(Payment), payment.Id, now),
                    token);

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
                    token);

                // Publish PaymentCollectedEvent to MassTransit RabbitMQ Message Queue
                await messageBus.PublishAsync(
                    new PaymentCollectedEvent(
                        paymentOrder.Id,
                        paymentOrder.BeneficiaryMemberId,
                        paymentOrder.Amount,
                        paymentOrder.BeneficiaryBankBin,
                        paymentOrder.BeneficiaryBankCode,
                        paymentOrder.BeneficiaryAccountNumber,
                        paymentOrder.BeneficiaryAccountHolderName,
                        now),
                    token);

                return Result<bool>.Success(true);
            },
            cancellationToken);
    }
}
