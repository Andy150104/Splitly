using System.Data;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Payouts.RequestPayout;

public sealed class RequestPayoutHandler(
    IPaymentOrderRepository paymentOrderRepository,
    IPayoutRepository payoutRepository,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Response>> HandleAsync(Guid memberId, Guid paymentOrderId, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            PaymentOrder? order = await paymentOrderRepository.GetByIdForUpdateAsync(paymentOrderId, token);
            if (order is null || order.BeneficiaryMemberId != memberId)
                return Result<Response>.Failure(ResultErrorType.NotFound, "PaymentOrderNotFound", "Payment order was not found.");
            if (order.Status != PaymentOrderStatus.Collected)
                return Result<Response>.Failure(ResultErrorType.Conflict, "PaymentNotCollected", "Only collected payments can be withdrawn.");

            Payout? payout = await payoutRepository.GetByPaymentOrderIdAsync(paymentOrderId, true, token);
            if (payout is null)
            {
                payout = new Payout(order.Id, memberId, "PayOS", order.Id.ToString("D"), order.Amount, 0, 0,
                    order.BeneficiaryBankBin, order.BeneficiaryBankCode, order.BeneficiaryAccountNumber, order.BeneficiaryAccountHolderName);
                await payoutRepository.AddAsync(payout, token);
            }
            return Result<Response>.Success(new Response(payout.Id, payout.Status.ToString(), payout.NetAmount));
        }, IsolationLevel.Serializable, cancellationToken);

    public sealed record Response(Guid PayoutId, string Status, decimal Amount);
}
