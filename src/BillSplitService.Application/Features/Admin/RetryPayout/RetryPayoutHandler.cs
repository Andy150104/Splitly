using System.Text.Json;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Admin.RetryPayout;

public sealed class RetryPayoutHandler(
    IPayoutRepository payoutRepository,
    IOutboxMessageRepository outboxMessageRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        Guid payoutId,
        Request? request,
        CancellationToken cancellationToken = default)
    {
        Payout? payout = await payoutRepository.GetByIdForUpdateAsync(payoutId, cancellationToken);
        if (payout is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "PayoutNotFound", "Payout was not found.");
        }

        if (payout.Status is not PayoutStatus.RequiresReview and not PayoutStatus.Failed and not PayoutStatus.RetryPending)
        {
            return Result<bool>.Failure(
                ResultErrorType.Conflict,
                "InvalidPayoutState",
                $"Payout in status '{payout.Status}' cannot be retried.");
        }

        DateTimeOffset now = clock.UtcNow;

        if (request is not null && !string.IsNullOrWhiteSpace(request.AccountNumber))
        {
            payout.UpdateDestination(
                request.BankBin ?? payout.BankBin,
                request.BankCode ?? payout.BankCode,
                request.AccountNumber,
                request.AccountHolderName ?? payout.AccountHolderName);
        }

        // A deliberate admin retry is a new provider request. Transient/unknown transport
        // retries inside the worker keep the same key, but a terminal reviewed attempt must
        // receive a new idempotency key or PayOS can replay the previous failed request.
        payout.PrepareRetry(Guid.NewGuid().ToString("D"));

        string outboxPayload = JsonSerializer.Serialize(new
        {
            PaymentOrderId = payout.PaymentOrderId,
            BeneficiaryMemberId = payout.BeneficiaryMemberId,
            Amount = payout.GrossAmount,
            BankBin = payout.BankBin,
            BankCode = payout.BankCode,
            AccountNumber = payout.AccountNumber,
            AccountHolderName = payout.AccountHolderName
        });

        await outboxMessageRepository.AddAsync(
            new OutboxMessage("ApprovedPayout", outboxPayload, now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    public sealed record Request(
        string? BankBin,
        string? BankCode,
        string? AccountNumber,
        string? AccountHolderName);
}
