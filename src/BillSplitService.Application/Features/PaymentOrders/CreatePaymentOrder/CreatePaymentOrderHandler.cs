using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Application.Features.PaymentOrders.CreatePaymentOrder;

public sealed class CreatePaymentOrderHandler(
    IBillRepository billRepository,
    IPayoutAccountRepository payoutAccountRepository,
    IPaymentOrderRepository paymentOrderRepository,
    IPayOsService payOsService,
    IUnitOfWork unitOfWork,
    IConfiguration configuration)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billSplitId,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(
            await GetBillIdBySplitIdAsync(billSplitId, cancellationToken),
            cancellationToken);

        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        BillSplit? split = bill.Splits.SingleOrDefault(item => item.Id == billSplitId);
        if (split is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillSplitNotFound", "Bill split was not found.");
        }

        if (split.Status == BillSplitStatus.Paid || split.RemainingAmount <= 0)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "SplitAlreadyPaid", "This bill split is already fully paid.");
        }

        // Beneficiary is the Bill Owner
        Guid ownerMemberId = bill.CreatedByMemberId;
        BeneficiaryPayoutAccount? ownerPayoutAccount =
            await payoutAccountRepository.GetDefaultAsync(ownerMemberId, cancellationToken);

        if (ownerPayoutAccount is null)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "PayoutAccountRequired",
                "The bill owner does not have a default beneficiary payout account configured.");
        }

        // Reuse active pending order if valid
        PaymentOrder? existingOrder = await paymentOrderRepository.GetByBillSplitIdAsync(billSplitId, cancellationToken);
        if (existingOrder is not null && existingOrder.Status == PaymentOrderStatus.Pending && !string.IsNullOrWhiteSpace(existingOrder.PaymentUrl))
        {
            return Result<Response>.Success(new Response(
                existingOrder.Id,
                existingOrder.ProviderOrderId,
                existingOrder.Amount,
                existingOrder.PaymentUrl ?? string.Empty,
                existingOrder.QrImageUrl ?? string.Empty));
        }

        long orderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string returnUrl = configuration["PayOS:ReturnUrl"] ?? "http://localhost:3000/bills";
        string cancelUrl = configuration["PayOS:CancelUrl"] ?? "http://localhost:3000/bills";
        string description = split.PaymentCode ?? $"SL{orderCode % 100000000:D8}";

        try
        {
            PayOsCreatePaymentResponse payOsResponse = await payOsService.CreatePaymentLinkAsync(
                new PayOsCreatePaymentRequest(
                    orderCode,
                    split.RemainingAmount,
                    description,
                    returnUrl,
                    cancelUrl),
                cancellationToken);

            var paymentOrder = new PaymentOrder(
                bill.Id,
                split.Id,
                ownerMemberId,
                split.RemainingAmount,
                bill.Currency,
                "PayOS",
                orderCode.ToString(),
                payOsResponse.PaymentUrl,
                payOsResponse.QrCode,
                payOsResponse.QrCode,
                ownerPayoutAccount.BankBin,
                ownerPayoutAccount.BankCode,
                ownerPayoutAccount.AccountNumber,
                ownerPayoutAccount.AccountHolderName);

            await paymentOrderRepository.AddAsync(paymentOrder, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Response>.Success(new Response(
                paymentOrder.Id,
                paymentOrder.ProviderOrderId,
                paymentOrder.Amount,
                payOsResponse.PaymentUrl,
                payOsResponse.QrCode));
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "PayOsServiceError",
                exception.Message);
        }
    }

    private async Task<Guid> GetBillIdBySplitIdAsync(Guid billSplitId, CancellationToken cancellationToken)
    {
        var bill = await billRepository.GetBySplitIdAsync(billSplitId, cancellationToken);
        return bill?.Id ?? Guid.Empty;
    }

    public sealed record Response(
        Guid PaymentOrderId,
        string ProviderOrderId,
        decimal Amount,
        string PaymentUrl,
        string QrCodeUrl);
}
