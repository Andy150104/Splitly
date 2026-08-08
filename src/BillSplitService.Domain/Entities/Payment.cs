using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class Payment : BaseEntity
{
    private Payment()
    {
    }

    internal Payment(
        Guid billSplitId,
        Guid paidByMemberId,
        decimal amount,
        string method,
        DateTimeOffset paidAtUtc,
        string? note,
        Guid? confirmedByMemberId)
    {
        BillSplitId = billSplitId;
        PaidByMemberId = paidByMemberId;
        Amount = amount;
        Method = method.Trim();
        PaidAtUtc = paidAtUtc;
        Note = note?.Trim();
        ConfirmedByMemberId = confirmedByMemberId;
    }

    public Guid BillSplitId { get; private set; }
    public Guid PaidByMemberId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset PaidAtUtc { get; private set; }
    public string Method { get; private set; } = "Manual";
    public string? Note { get; private set; }
    public Guid? ConfirmedByMemberId { get; private set; }

    public BillSplit BillSplit { get; private set; } = null!;
    public Member PaidByMember { get; private set; } = null!;
}
