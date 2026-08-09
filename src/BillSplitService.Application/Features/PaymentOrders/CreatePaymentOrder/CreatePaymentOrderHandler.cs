using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Application.Services;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.PaymentOrders.CreatePaymentOrder;

public sealed class CreatePaymentOrderHandler(
    IBillRepository billRepository,
    IPayoutAccountRepository payoutAccountRepository,
    IPaymentOrderRepository paymentOrderRepository,
    PayOsPaymentOrderFactory paymentOrderFactory,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billSplitId,
        CancellationToken cancellationToken = default)
    {
        Bill? billReference = await billRepository.GetBySplitIdAsync(billSplitId, cancellationToken);
        if (billReference is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billReference.Id, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        BillSplit? split = bill.Splits.SingleOrDefault(item => item.Id == billSplitId);
        if (split is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillSplitNotFound", "Bill split was not found.");
        }

        if (actorMemberId != bill.CreatedByMemberId && actorMemberId != split.MemberId)
        {
            return Result<Response>.Failure(
                ResultErrorType.Forbidden,
                "PaymentOrderAccessDenied",
                "Only the bill owner or the assigned member can create this payment order.");
        }

        if (bill.Status is BillStatus.Draft or BillStatus.Cancelled)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "BillNotCollectible",
                "Payment orders can only be created for an active published bill.");
        }

        if (split.Status == BillSplitStatus.Paid || split.RemainingAmount <= 0)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "SplitAlreadyPaid", "This bill split is already fully paid.");
        }

        PaymentOrder? existingOrder = await paymentOrderRepository.GetByBillSplitIdAsync(billSplitId, cancellationToken);
        if (existingOrder is { Status: PaymentOrderStatus.Pending } &&
            !string.IsNullOrWhiteSpace(existingOrder.PaymentUrl) &&
            !string.IsNullOrWhiteSpace(existingOrder.QrImageUrl))
        {
            return Result<Response>.Success(ToResponse(existingOrder));
        }

        if (existingOrder is { Status: PaymentOrderStatus.Pending })
        {
            // Never keep two locally-active orders for the same split. This does not replace
            // provider-side cancellation, but it prevents an unusable legacy order from being
            // treated as collectible by Splitly after a replacement is issued.
            existingOrder.Cancel();
        }

        BeneficiaryPayoutAccount? payoutAccount = null;
        if (bill.ReceivingPaymentAccountId is Guid payoutAccountId)
        {
            payoutAccount = await payoutAccountRepository.GetOwnedByIdAsync(
                bill.CreatedByMemberId,
                payoutAccountId,
                cancellationToken: cancellationToken);
        }

        // Compatibility/recovery for bills published by the legacy direct-VietQR flow, where
        // ReceivingPaymentAccountId could point at a different account aggregate.
        payoutAccount ??= await payoutAccountRepository.GetDefaultAsync(bill.CreatedByMemberId, cancellationToken);

        if (payoutAccount is null || !payoutAccount.IsActive)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "PayoutAccountRequired",
                "The bill owner does not have the active beneficiary payout account used by this bill.");
        }

        try
        {
            PaymentOrder paymentOrder = await paymentOrderFactory.CreateAsync(
                bill,
                split,
                payoutAccount,
                cancellationToken);

            await paymentOrderRepository.AddAsync(paymentOrder, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<Response>.Success(ToResponse(paymentOrder));
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "PayOsServiceError",
                exception.Message);
        }
    }

    private static Response ToResponse(PaymentOrder paymentOrder) =>
        new(
            paymentOrder.Id,
            paymentOrder.ProviderOrderId,
            paymentOrder.Amount,
            paymentOrder.PaymentUrl ?? string.Empty,
            paymentOrder.QrImageUrl ?? string.Empty);

    public sealed record Response(
        Guid PaymentOrderId,
        string ProviderOrderId,
        decimal Amount,
        string PaymentUrl,
        string QrCodeUrl);
}
