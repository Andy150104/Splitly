using System.Text.Json;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BillSplitService.Infrastructure.Workers;

internal sealed class PayoutOutboxWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PayoutOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("PayoutOutboxWorker starting execution...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxBatchAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled error in PayoutOutboxWorker loop");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessOutboxBatchAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
        var payoutRepository = scope.ServiceProvider.GetRequiredService<IPayoutRepository>();
        var payOsService = scope.ServiceProvider.GetRequiredService<IPayOsService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        IReadOnlyCollection<OutboxMessage> messages =
            await outboxRepository.GetUnprocessedAsync(batchSize: 10, cancellationToken);

        foreach (OutboxMessage message in messages)
        {
            if (message.Type != "InitiatePayout")
            {
                message.MarkProcessed(clock.UtcNow);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                continue;
            }

            try
            {
                await ProcessPayoutAsync(
                    message,
                    payoutRepository,
                    payOsService,
                    unitOfWork,
                    clock,
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Failed processing OutboxMessage {MessageId}", message.Id);
                // Leave ProcessedAtUtc null so transient failures can retry. The provider call is
                // protected by the stable payout idempotency key.
                message.MarkFailed(exception.Message);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private async Task ProcessPayoutAsync(
        OutboxMessage message,
        IPayoutRepository payoutRepository,
        IPayOsService payOsService,
        IUnitOfWork unitOfWork,
        IClock clock,
        CancellationToken cancellationToken)
    {
        using JsonDocument doc = JsonDocument.Parse(message.Payload);
        JsonElement root = doc.RootElement;

        Guid paymentOrderId = root.GetProperty("PaymentOrderId").GetGuid();
        Guid beneficiaryMemberId = root.GetProperty("BeneficiaryMemberId").GetGuid();
        decimal amount = root.GetProperty("Amount").GetDecimal();
        string bankBin = root.GetProperty("BankBin").GetString() ?? string.Empty;
        string bankCode = root.GetProperty("BankCode").GetString() ?? string.Empty;
        string accountNumber = root.GetProperty("AccountNumber").GetString() ?? string.Empty;
        string accountHolderName = root.GetProperty("AccountHolderName").GetString() ?? string.Empty;

        string initialIdempotencyKey = paymentOrderId.ToString("D");
        DateTimeOffset now = clock.UtcNow;

        Payout? payout = await payoutRepository.GetByPaymentOrderIdAsync(
            paymentOrderId,
            forUpdate: true,
            cancellationToken);

        if (payout is null)
        {
            payout = new Payout(
                paymentOrderId,
                beneficiaryMemberId,
                "PayOS",
                initialIdempotencyKey,
                amount,
                providerFee: 0,
                platformFee: 0,
                bankBin,
                bankCode,
                accountNumber,
                accountHolderName);

            await payoutRepository.AddAsync(payout, cancellationToken);
        }

        if (payout.Status == PayoutStatus.Settled)
        {
            message.MarkProcessed(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        // Once PayOS has accepted a payout, do NOT POST another payout every worker cycle.
        // Poll the same provider payout until it reaches a terminal state.
        if (payout.Status == PayoutStatus.Processing && !string.IsNullOrWhiteSpace(payout.ProviderPayoutId))
        {
            PayOsPayoutStatusResponse status = await payOsService.GetPayoutAsync(
                payout.ProviderPayoutId,
                cancellationToken);

            if (IsSucceeded(status.Status))
            {
                payout.MarkSettled(now);
                message.MarkProcessed(now);
                logger.LogInformation(
                    "Successfully settled payout {PayoutId} for payment order {PaymentOrderId}",
                    payout.Id,
                    paymentOrderId);
            }
            else if (IsProcessing(status.Status) || IsTransportError(status.ErrorCode))
            {
                message.MarkFailed(status.ErrorMessage ?? $"PayOS payout is {status.Status}.");
            }
            else
            {
                payout.MarkRequiresReview(
                    status.ErrorCode ?? status.Status,
                    status.ErrorMessage ?? $"PayOS payout reached terminal state {status.Status}.");
                message.MarkProcessed(now);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        if (payout.Status is PayoutStatus.RequiresReview or PayoutStatus.Failed)
        {
            // Automatic retries stop for business/terminal failures. Admin retry flow can update
            // the destination and enqueue a new attempt deliberately.
            message.MarkProcessed(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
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
            cancellationToken);

        if (IsTransportError(response.ErrorCode))
        {
            // Unknown transport outcome: retry with the SAME idempotency key. Never invent a
            // success status locally.
            message.MarkFailed(response.ErrorMessage ?? "PayOS payout transport failure.");
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(response.PayoutId))
        {
            payout.MarkRequiresReview(
                response.ErrorCode ?? "PayoutRejected",
                response.ErrorMessage ?? "PayOS rejected the payout request.");
            message.MarkProcessed(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        payout.MarkProcessing(response.PayoutId, now);

        if (IsSucceeded(response.Status))
        {
            payout.MarkSettled(now);
            message.MarkProcessed(now);
        }
        else if (IsProcessing(response.Status))
        {
            // Keep the outbox message open; the next cycle polls this payout id.
            message.MarkFailed($"PayOS payout is {response.Status}.");
        }
        else
        {
            payout.MarkRequiresReview(
                response.ErrorCode ?? response.Status,
                response.ErrorMessage ?? $"PayOS payout reached terminal state {response.Status}.");
            message.MarkProcessed(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static bool IsSucceeded(string status) =>
        status.Equals("SUCCEEDED", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("SETTLED", StringComparison.OrdinalIgnoreCase);

    private static bool IsProcessing(string status) =>
        status.Equals("PROCESSING", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("PENDING", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("APPROVED", StringComparison.OrdinalIgnoreCase);

    private static bool IsTransportError(string? errorCode) =>
        string.Equals(errorCode, "TransportError", StringComparison.OrdinalIgnoreCase);
}
