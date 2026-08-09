using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Admin.ListReviewRequiredPayouts;

public sealed class ListReviewRequiredPayoutsHandler(
    IPayoutRepository payoutRepository)
{
    public async Task<Result<IReadOnlyCollection<Item>>> HandleAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Payout> payouts = await payoutRepository.ListReviewRequiredAsync(cancellationToken);

        IReadOnlyCollection<Item> items = payouts.Select(payout => new Item(
            payout.Id,
            payout.PaymentOrderId,
            payout.BeneficiaryMemberId,
            payout.Provider,
            payout.IdempotencyKey,
            payout.GrossAmount,
            payout.NetAmount,
            payout.BankBin,
            payout.BankCode,
            payout.AccountNumber,
            payout.AccountHolderName,
            payout.Status.ToString(),
            payout.AttemptCount,
            payout.FailureCode,
            payout.FailureMessage,
            payout.CreatedAtUtc,
            payout.SubmittedAtUtc)).ToArray();

        return Result<IReadOnlyCollection<Item>>.Success(items);
    }

    public sealed record Item(
        Guid PayoutId,
        Guid PaymentOrderId,
        Guid BeneficiaryMemberId,
        string Provider,
        string IdempotencyKey,
        decimal GrossAmount,
        decimal NetAmount,
        string BankBin,
        string BankCode,
        string AccountNumber,
        string AccountHolderName,
        string Status,
        int AttemptCount,
        string? FailureCode,
        string? FailureMessage,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? SubmittedAtUtc);
}
