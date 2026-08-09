using System.Threading;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Application.Services;

public sealed class PayOsPaymentOrderFactory(
    IPayOsService payOsService,
    IVietQrService vietQrService,
    IConfiguration configuration)
{
    private static long _lastOrderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public async Task<PaymentOrder> CreateAsync(
        Bill bill,
        BillSplit split,
        BeneficiaryPayoutAccount payoutAccount,
        CancellationToken cancellationToken = default)
    {
        if (split.RemainingAmount <= 0)
        {
            throw new InvalidOperationException("A PayOS payment order requires an outstanding split amount.");
        }

        if (string.IsNullOrWhiteSpace(split.PaymentCode))
        {
            throw new InvalidOperationException("A PayOS payment order requires a payment code.");
        }

        long orderCode = NextOrderCode();
        string returnUrl = configuration["PayOS:ReturnUrl"] ?? "http://localhost:3000/bills";
        string cancelUrl = configuration["PayOS:CancelUrl"] ?? "http://localhost:3000/bills";

        PayOsCreatePaymentResponse response = await payOsService.CreatePaymentLinkAsync(
            new PayOsCreatePaymentRequest(
                orderCode,
                split.RemainingAmount,
                split.PaymentCode,
                returnUrl,
                cancelUrl),
            cancellationToken);

        string qrImageUrl = vietQrService.BuildPaymentQrImageUrl(
            response.BankBin,
            response.AccountNumber,
            response.AccountName,
            response.Amount,
            response.Description);

        return new PaymentOrder(
            bill.Id,
            split.Id,
            bill.CreatedByMemberId,
            split.RemainingAmount,
            bill.Currency,
            "PayOS",
            response.OrderCode.ToString(),
            response.PaymentUrl,
            response.QrCode,
            qrImageUrl,
            payoutAccount.BankBin,
            payoutAccount.BankCode,
            payoutAccount.AccountNumber,
            payoutAccount.AccountHolderName);
    }

    private static long NextOrderCode()
    {
        while (true)
        {
            long current = Volatile.Read(ref _lastOrderCode);
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long next = Math.Max(now, current + 1);
            if (Interlocked.CompareExchange(ref _lastOrderCode, next, current) == current)
            {
                return next;
            }
        }
    }
}
