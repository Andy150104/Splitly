using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Events;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace BillSplitService.Infrastructure.Messaging.Consumers;

public sealed class PaymentCollectedConsumer(
    IPayoutRepository payoutRepository,
    IPayOsService payOsService,
    IUnitOfWork unitOfWork,
    IClock clock,
    ILogger<PaymentCollectedConsumer> logger) : IConsumer<PaymentCollectedEvent>
{
    public async Task Consume(ConsumeContext<PaymentCollectedEvent> context)
    {
        PaymentCollectedEvent message = context.Message;
        logger.LogInformation(
            "[MassTransit RabbitMQ Queue] Consumed PaymentCollectedEvent for PaymentOrder {PaymentOrderId}, Amount: {Amount} VNĐ",
            message.PaymentOrderId,
            message.Amount);

        string initialIdempotencyKey = message.PaymentOrderId.ToString("D");
        DateTimeOffset now = clock.UtcNow;

        Payout? payout = await payoutRepository.GetByPaymentOrderIdAsync(
            message.PaymentOrderId,
            forUpdate: true,
            cancellationToken: context.CancellationToken);

        if (payout is null)
        {
            payout = new Payout(
                message.PaymentOrderId,
                message.BeneficiaryMemberId,
                "PayOS",
                initialIdempotencyKey,
                message.Amount,
                providerFee: 0,
                platformFee: 0,
                message.BankBin,
                message.BankCode,
                message.AccountNumber,
                message.AccountHolderName);

            await payoutRepository.AddAsync(payout, context.CancellationToken);
            await unitOfWork.SaveChangesAsync(context.CancellationToken);
        }

        if (payout.Status == PayoutStatus.Settled)
        {
            logger.LogInformation("[MassTransit RabbitMQ Queue] Payout {PayoutId} is already settled.", payout.Id);
            return;
        }

        if (payout.Status == PayoutStatus.Processing && !string.IsNullOrWhiteSpace(payout.ProviderPayoutId))
        {
            PayOsPayoutStatusResponse status = await payOsService.GetPayoutAsync(
                payout.ProviderPayoutId,
                context.CancellationToken);

            if (IsSucceeded(status.Status))
            {
                payout.MarkSettled(now);
                logger.LogInformation(
                    "[MassTransit RabbitMQ Queue] Successfully settled payout {PayoutId} for payment order {PaymentOrderId}",
                    payout.Id,
                    message.PaymentOrderId);
            }
            else if (IsProcessing(status.Status) || IsTransportError(status.ErrorCode))
            {
                logger.LogInformation("[MassTransit RabbitMQ Queue] PayOS payout is still processing ({Status}).", status.Status);
            }
            else
            {
                payout.MarkRequiresReview(
                    status.ErrorCode ?? status.Status,
                    status.ErrorMessage ?? $"PayOS payout reached terminal state {status.Status}.");
            }

            await unitOfWork.SaveChangesAsync(context.CancellationToken);
            return;
        }

        if (payout.Status is PayoutStatus.RequiresReview or PayoutStatus.Failed)
        {
            return;
        }

        PayOsCreatePayoutResponse response = await payOsService.CreatePayoutAsync(
            new PayOsCreatePayoutRequest(
                payout.IdempotencyKey,
                payout.GrossAmount,
                payout.BankBin,
                payout.AccountNumber,
                payout.AccountHolderName,
                "Splitly payout"),
            context.CancellationToken);

        if (IsTransportError(response.ErrorCode))
        {
            logger.LogWarning("[MassTransit RabbitMQ Queue] Transport error when calling PayOS create payout: {Error}", response.ErrorMessage);
            return;
        }

        if (string.IsNullOrWhiteSpace(response.PayoutId))
        {
            payout.MarkRequiresReview(
                response.ErrorCode ?? "PayoutRejected",
                response.ErrorMessage ?? "PayOS rejected the payout request.");
            await unitOfWork.SaveChangesAsync(context.CancellationToken);
            return;
        }

        payout.MarkProcessing(response.PayoutId, now);

        if (IsSucceeded(response.Status))
        {
            payout.MarkSettled(now);
            logger.LogInformation(
                "[MassTransit RabbitMQ Queue] Immediately settled payout {PayoutId} via PayOS (ProviderPayoutId: {ProviderPayoutId})",
                payout.Id,
                response.PayoutId);
        }
        else if (IsProcessing(response.Status))
        {
            logger.LogInformation(
                "[MassTransit RabbitMQ Queue] PayOS accepted payout {PayoutId} as processing ({Status}).",
                payout.Id,
                response.Status);
        }
        else
        {
            payout.MarkRequiresReview(
                response.ErrorCode ?? response.Status,
                response.ErrorMessage ?? $"PayOS payout reached terminal state {response.Status}.");
        }

        await unitOfWork.SaveChangesAsync(context.CancellationToken);
    }

    private static bool IsSucceeded(string? status) =>
        string.Equals(status, "PAID", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "SUCCEEDED", StringComparison.OrdinalIgnoreCase);

    private static bool IsProcessing(string? status) =>
        string.Equals(status, "PENDING", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "PROCESSING", StringComparison.OrdinalIgnoreCase);

    private static bool IsTransportError(string? errorCode) =>
        string.Equals(errorCode, "NETWORK_ERROR", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(errorCode, "TIMEOUT", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(errorCode, "HTTP_500", StringComparison.OrdinalIgnoreCase);
}
