using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class PayoutRepository(BillSplitDbContext dbContext)
    : Repository<Payout>(dbContext), IPayoutRepository
{
    public Task<Payout?> GetByPaymentOrderIdAsync(
        Guid paymentOrderId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Payout> query = DbContext.Payouts;
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(payout => payout.PaymentOrderId == paymentOrderId, cancellationToken);
    }

    public Task<Payout?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Payout> query = DbContext.Payouts;
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(payout => payout.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Payout>> ListReviewRequiredAsync(
        CancellationToken cancellationToken = default)
    {
        return await DbContext.Payouts
            .AsNoTracking()
            .Where(payout => payout.Status == PayoutStatus.AwaitingApproval || payout.Status == PayoutStatus.RequiresReview || payout.Status == PayoutStatus.Failed)
            .OrderByDescending(payout => payout.CreatedAtUtc)
            .ToArrayAsync(cancellationToken);
    }
}
