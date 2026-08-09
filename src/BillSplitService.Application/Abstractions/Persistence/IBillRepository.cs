using BillSplitService.Domain.Entities;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IBillRepository : IRepository<Bill>
{
    Task<Bill?> GetWithSplitsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Bill?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Bill?> GetBySplitIdAsync(Guid splitId, CancellationToken cancellationToken = default);


    Task<Bill?> GetByPaymentCodeAsync(
        string paymentCode,
        CancellationToken cancellationToken = default);

    Task<bool> PaymentCodeExistsAsync(
        string paymentCode,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Bill>> ListOwnedAsync(
        Guid ownerMemberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Bill>> ListOwedAsync(
        Guid memberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default);
}
