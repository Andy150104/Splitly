using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.Bills.GetBill;

public sealed class GetBillHandler(IBillRepository billRepository)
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
        var members = visibleSplits.Select(split => new MemberItem(
            split.MemberId,
            split.Member.FullName,
            split.EmailSnapshot,
            split.Amount,
            split.PaidAmount,
            split.RemainingAmount,
            split.Status.ToString(),
            split.PaidAtUtc,
            split.ReminderCount,
            split.Payments.Select(payment => new PaymentItem(
                payment.Id,
                payment.Amount,
                payment.Method,
                payment.PaidAtUtc,
                payment.Note)).ToArray())).ToArray();

        int paidMembers = bill.Splits.Count(split => split.RemainingAmount == 0);
        int overdueMembers = bill.Splits.Count(split => split.Status.ToString() == "Overdue");
        decimal completionPercentage = bill.TotalAmount == 0 ? 0 : decimal.Round(bill.PaidAmount / bill.TotalAmount * 100, 2);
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
            members));
    }

    public sealed record PaymentItem(Guid PaymentId, decimal Amount, string Method, DateTimeOffset PaidAtUtc, string? Note);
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
        IReadOnlyCollection<MemberItem> Members);
}
