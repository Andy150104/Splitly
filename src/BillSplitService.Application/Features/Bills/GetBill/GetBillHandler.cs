using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.GetBill;

public sealed class GetBillHandler(
    IBillRepository billRepository,
    IPaymentOrderRepository paymentOrderRepository,
    IVietQrService vietQrService)
{
    public async Task<Result<Response>> HandleAsync(Guid actorMemberId, Guid billId, CancellationToken cancellationToken = default)
    {
        var bill = await billRepository.GetDetailsAsync(billId, cancellationToken);
        var ownSplit = bill?.Splits.SingleOrDefault(split => split.MemberId == actorMemberId);
        bool isOwner = bill?.CreatedByMemberId == actorMemberId;
        if (bill is null || (!isOwner && ownSplit is null))
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        var visibleSplits = isOwner ? bill.Splits : [ownSplit!];
        var members = new List<MemberItem>();

        foreach (var split in visibleSplits)
        {
            string? transferContent = null;
            string? paymentQrImageUrl = null;
            string? paymentUrl = null;

            // Conditional QR visibility rule: ONLY show QR and payment link if member has NOT completed payment (RemainingAmount > 0)
            if (bill.Status is not BillStatus.Draft and not BillStatus.Cancelled && split.RemainingAmount > 0)
            {
                transferContent = split.PaymentCode ?? $"SPLITLY {split.Id:N}";

                // Check for PayOS PaymentOrder
                PaymentOrder? paymentOrder = await paymentOrderRepository.GetByBillSplitIdAsync(split.Id, cancellationToken);
                if (paymentOrder is not null && !string.IsNullOrWhiteSpace(paymentOrder.QrImageUrl))
                {
                    paymentQrImageUrl = paymentOrder.QrImageUrl;
                    paymentUrl = paymentOrder.PaymentUrl;
                }
                else if (bill.HasVietQrPaymentDestination && string.Equals(bill.Currency, "VND", StringComparison.OrdinalIgnoreCase))
                {
                    paymentQrImageUrl = vietQrService.BuildPaymentQrImageUrl(
                        bill.PaymentBankBin!,
                        bill.PaymentAccountNumber!,
                        bill.PaymentAccountName!,
                        split.RemainingAmount,
                        transferContent);
                }
            }

            members.Add(new MemberItem(
                split.MemberId,
                split.Member.FullName,
                split.EmailSnapshot,
                split.Amount,
                split.PaidAmount,
                split.RemainingAmount,
                split.Status.ToString(),
                split.PaidAtUtc,
                split.ReminderCount,
                paymentQrImageUrl,
                paymentUrl,
                transferContent,
                split.Payments.Select(payment => new PaymentItem(
                    payment.Id,
                    payment.Amount,
                    payment.Method,
                    payment.PaidAtUtc,
                    payment.Note)).ToArray()));
        }

        int paidMembers = bill.Splits.Count(split => split.RemainingAmount == 0);
        int overdueMembers = bill.Splits.Count(split => split.Status.ToString() == "Overdue");
        decimal completionPercentage = bill.TotalAmount == 0 ? 0 : decimal.Round(bill.PaidAmount / bill.TotalAmount * 100, 2);
        PaymentDestinationItem? paymentDestination = bill.HasVietQrPaymentDestination
            ? new PaymentDestinationItem(
                bill.PaymentBankBin!,
                bill.PaymentBankName!,
                bill.PaymentAccountNumber!,
                bill.PaymentAccountName!,
                bill.ReceivingPaymentAccountId)
            : null;

        return Result<Response>.Success(new Response(
            bill.Id,
            bill.Title,
            bill.Description,
            bill.TotalAmount,
            bill.Currency,
            bill.BillDate,
            bill.DueDate,
            bill.Status.ToString(),
            isOwner,
            bill.PaidAmount,
            bill.OutstandingAmount,
            paidMembers,
            bill.Splits.Count - paidMembers,
            overdueMembers,
            completionPercentage,
            paymentDestination,
            members));
    }

    public sealed record PaymentItem(Guid PaymentId, decimal Amount, string Method, DateTimeOffset PaidAtUtc, string? Note);
    public sealed record PaymentDestinationItem(
        string BankBin,
        string BankName,
        string AccountNumber,
        string AccountName,
        Guid? PaymentAccountId);
    public sealed record MemberItem(
        Guid MemberId,
        string Name,
        string Email,
        decimal AssignedAmount,
        decimal PaidAmount,
        decimal RemainingAmount,
        string Status,
        DateTimeOffset? PaidAtUtc,
        int ReminderCount,
        string? PaymentQrImageUrl,
        string? PaymentUrl,
        string? TransferContent,
        IReadOnlyCollection<PaymentItem> Payments);
    public sealed record Response(
        Guid BillId,
        string Title,
        string? Description,
        decimal TotalAmount,
        string Currency,
        DateOnly? BillDate,
        DateOnly? DueDate,
        string Status,
        bool IsOwner,
        decimal CollectedAmount,
        decimal RemainingAmount,
        int PaidMemberCount,
        int UnpaidMemberCount,
        int OverdueMemberCount,
        decimal CompletionPercentage,
        PaymentDestinationItem? PaymentDestination,
        IReadOnlyCollection<MemberItem> Members);
}
