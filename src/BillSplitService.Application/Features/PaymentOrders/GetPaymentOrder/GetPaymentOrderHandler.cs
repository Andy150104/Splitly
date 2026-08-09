using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.PaymentOrders.GetPaymentOrder;

public sealed class GetPaymentOrderHandler(
    IPaymentOrderRepository paymentOrderRepository)
{
    public async Task<Result<Response>> HandleAsync(
        Guid paymentOrderId,
        CancellationToken cancellationToken = default)
    {
        PaymentOrder? order = await paymentOrderRepository.GetByIdAsync(paymentOrderId, cancellationToken);
        if (order is null)
        {
            return Result<Response>.Failure(
                ResultErrorType.NotFound,
                "PaymentOrderNotFound",
                "Payment order was not found.");
        }

        return Result<Response>.Success(new Response(
            order.Id,
            order.BillId,
            order.BillSplitId,
            order.ProviderOrderId,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.PaymentUrl,
            order.QrImageUrl,
            order.CollectedAtUtc));
    }

    public sealed record Response(
        Guid PaymentOrderId,
        Guid BillId,
        Guid BillSplitId,
        string ProviderOrderId,
        decimal Amount,
        string Currency,
        string Status,
        string? PaymentUrl,
        string? QrImageUrl,
        DateTimeOffset? CollectedAtUtc);
}
