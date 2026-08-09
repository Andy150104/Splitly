using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class PaymentOrderRepository(BillSplitDbContext dbContext)
    : Repository<PaymentOrder>(dbContext), IPaymentOrderRepository
{
    public Task<PaymentOrder?> GetByProviderOrderIdAsync(
        string provider,
        string providerOrderId,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<PaymentOrder> query = DbContext.PaymentOrders;
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(
            order => order.Provider == provider && order.ProviderOrderId == providerOrderId,
            cancellationToken);
    }

    public Task<PaymentOrder?> GetByBillSplitIdAsync(
        Guid billSplitId,
        CancellationToken cancellationToken = default) =>
        DbContext.PaymentOrders
            .OrderByDescending(order => order.CreatedAtUtc)
            .FirstOrDefaultAsync(
                order => order.BillSplitId == billSplitId,
                cancellationToken);
}
