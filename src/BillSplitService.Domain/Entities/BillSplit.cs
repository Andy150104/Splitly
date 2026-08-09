using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class BillSplit : BaseEntity
{
    private BillSplit()
    {
    }

    internal BillSplit(Guid billId, Guid memberId, string emailSnapshot, decimal amount = 0)
    {
        BillId = billId;
        MemberId = memberId;
        EmailSnapshot = emailSnapshot.Trim().ToLowerInvariant();
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public Guid BillId { get; private set; }
    public Guid MemberId { get; private set; }
    public string EmailSnapshot { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public BillSplitStatus Status { get; private set; } = BillSplitStatus.Pending;
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public int ReminderCount { get; private set; }
    public DateTimeOffset? LastReminderAtUtc { get; private set; }
    public string? PaymentCode { get; private set; }
    public decimal RemainingAmount => Amount - PaidAmount;

    public Bill Bill { get; private set; } = null!;
    public Member Member { get; private set; } = null!;
    public ICollection<Payment> Payments { get; private set; } = [];

    internal void AssignAmount(decimal amount)
    {
        if (PaidAmount > 0)
        {
            throw new InvalidOperationException("A paid split cannot be reassigned.");
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Status = BillSplitStatus.AwaitingPayment;
    }

    public void AssignPaymentCode(string paymentCode)
    {
        if (Status == BillSplitStatus.Paid || PaidAmount > 0)
        {
            throw new InvalidOperationException("A paid split cannot receive a new payment code.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(paymentCode);
        string normalized = paymentCode.Trim().ToUpperInvariant();
        if (normalized.Length is < 4 or > 32 || normalized.Any(character => !char.IsLetterOrDigit(character)))
        {
            throw new ArgumentException("Payment code must contain 4 to 32 letters or digits.", nameof(paymentCode));
        }

        PaymentCode = normalized;
    }

    public Payment RecordPayment(
        decimal amount,
        Guid paidByMemberId,
        string? note = null,
        string method = "Manual",
        DateTimeOffset? paidAtUtc = null,
        Guid? confirmedByMemberId = null)
    {
        if (Status == BillSplitStatus.Cancelled)
        {
            throw new InvalidOperationException("A cancelled bill split cannot receive a payment.");
        }

        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        var remainingAmount = Amount - PaidAmount;

        if (normalizedAmount <= 0 || normalizedAmount > remainingAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment must be positive and cannot exceed the outstanding amount.");
        }

        var payment = new Payment(
            Id,
            paidByMemberId,
            normalizedAmount,
            method,
            paidAtUtc ?? DateTimeOffset.UtcNow,
            note,
            confirmedByMemberId);
        Payments.Add(payment);
        PaidAmount += normalizedAmount;
        Status = PaidAmount == Amount ? BillSplitStatus.Paid : BillSplitStatus.PartiallyPaid;
        PaidAtUtc = Status == BillSplitStatus.Paid ? payment.PaidAtUtc : null;
        return payment;
    }


    public void MarkReminderSent(DateTimeOffset sentAtUtc)
    {
        if (RemainingAmount <= 0)
        {
            throw new InvalidOperationException("A paid member must not receive payment reminders.");
        }

        ReminderCount++;
        LastReminderAtUtc = sentAtUtc;
    }

    internal void RefreshOverdueStatus(bool isOverdue)
    {
        if (Status == BillSplitStatus.Paid || Status == BillSplitStatus.Cancelled)
        {
            return;
        }

        Status = isOverdue
            ? BillSplitStatus.Overdue
            : PaidAmount > 0
                ? BillSplitStatus.PartiallyPaid
                : BillSplitStatus.AwaitingPayment;
    }

    internal void Cancel() => Status = BillSplitStatus.Cancelled;
}
