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

        if (messages.Count == 0)
        {
            return;
        }

        foreach (OutboxMessage message in messages)
        {
            if (message.Type != "InitiatePayout")
            {
                message.MarkProcessed(clock.UtcNow);
                continue;
            }

            try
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

                string idempotencyKey = $"payout:{paymentOrderId}";
                DateTimeOffset now = clock.UtcNow;

                Payout? payout = await payoutRepository.GetByPaymentOrderIdAsync(paymentOrderId, forUpdate: true, cancellationToken);
                if (payout is null)
                {
                    payout = new Payout(
                        paymentOrderId,
                        beneficiaryMemberId,
                        "PayOS",
                        idempotencyKey,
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
                    continue;
                }

                PayOsCreatePayoutResponse response = await payOsService.CreatePayoutAsync(
                    new PayOsCreatePayoutRequest(
                        idempotencyKey,
                        amount,
                        bankBin,
                        accountNumber,
                        accountHolderName,
                        $"Payout for payment order {paymentOrderId}"),
                    cancellationToken);

                payout.MarkProcessing(response.PayoutId, now);

                if (response.Status is "SUCCESS" or "Settled")
                {
                    payout.MarkSettled(now);
                    message.MarkProcessed(now);
                    logger.LogInformation("Successfully settled payout {PayoutId} for order {OrderId}", payout.Id, paymentOrderId);
                }
                else
                {
                    payout.MarkRequiresReview(response.ErrorCode ?? "PayoutFailed", response.ErrorMessage ?? "Provider payout failed");
                    message.MarkFailed(response.ErrorMessage ?? "Payout failed");
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed processing OutboxMessage {MessageId}", message.Id);
                message.MarkFailed(exception.Message);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
