using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IPayoutRepository : IRepository<Payout>
{
    Task<Payout?> GetByPaymentOrderIdAsync(
        Guid paymentOrderId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<Payout?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Payout>> ListReviewRequiredAsync(
        CancellationToken cancellationToken = default);
}
