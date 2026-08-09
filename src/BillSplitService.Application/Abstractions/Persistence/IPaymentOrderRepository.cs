using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IPaymentOrderRepository : IRepository<PaymentOrder>
{
    Task<PaymentOrder?> GetByProviderOrderIdAsync(
        string provider,
        string providerOrderId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<PaymentOrder?> GetByBillSplitIdAsync(
        Guid billSplitId,
        CancellationToken cancellationToken = default);
}
