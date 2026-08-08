using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class Bill : AuditableEntity, IAggregateRoot
{
    private Bill()
    {
    }

    public Bill(
        string title,
        decimal totalAmount,
        string currency,
        Guid createdByMemberId,
        Guid? expenseGroupId = null,
        DateOnly? dueDate = null,
        string? description = null,
        DateOnly? billDate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        if (totalAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount must be greater than zero.");
        }

        string normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency == "VND" && totalAmount != decimal.Truncate(totalAmount))
        {
            throw new ArgumentException("VND amounts cannot contain fractional units.", nameof(totalAmount));
        }

        Title = title.Trim();
        Description = description?.Trim();
        TotalAmount = decimal.Round(totalAmount, 2, MidpointRounding.AwayFromZero);
        Currency = normalizedCurrency;
        CreatedByMemberId = createdByMemberId;
        ExpenseGroupId = expenseGroupId;
        DueDate = dueDate;
        BillDate = billDate;

        if (dueDate.HasValue && billDate.HasValue && dueDate < billDate)
        {
            throw new ArgumentException("Due date cannot be earlier than bill date.", nameof(dueDate));
        }
    }

    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = "VND";
    public DateOnly? DueDate { get; private set; }
    public DateOnly? BillDate { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public BillStatus Status { get; private set; } = BillStatus.Draft;
    public Guid CreatedByMemberId { get; private set; }
    public Guid? ExpenseGroupId { get; private set; }
    public BillSplitMethod? SplitMethod { get; private set; }

    public Member CreatedByMember { get; private set; } = null!;
    public ExpenseGroup? ExpenseGroup { get; private set; }
    public ICollection<BillSplit> Splits { get; private set; } = [];

    public decimal PaidAmount => Splits.Sum(split => split.PaidAmount);
    public decimal OutstandingAmount => TotalAmount - PaidAmount;
    public bool IsFullyPaid => Splits.Count > 0 && Splits.All(split => split.Status == BillSplitStatus.Paid);

    public void UpdateDraft(
        string title,
        decimal totalAmount,
        string currency,
        DateOnly? billDate,
        DateOnly? dueDate,
        string? description)
    {
        EnsureDraft();
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        if (totalAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount));
        }

        if (dueDate.HasValue && billDate.HasValue && dueDate < billDate)
        {
            throw new ArgumentException("Due date cannot be earlier than bill date.", nameof(dueDate));
        }

        string normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency == "VND" && totalAmount != decimal.Truncate(totalAmount))
        {
            throw new ArgumentException("VND amounts cannot contain fractional units.", nameof(totalAmount));
        }

        Title = title.Trim();
        TotalAmount = decimal.Round(totalAmount, 2, MidpointRounding.AwayFromZero);
        Currency = normalizedCurrency;
        BillDate = billDate;
        DueDate = dueDate;
        Description = description?.Trim();

    }

    public void AddMember(Guid memberId, string emailSnapshot)
    {
        EnsureDraft();
        if (Splits.Any(split => split.MemberId == memberId || split.EmailSnapshot == emailSnapshot.Trim().ToLowerInvariant()))
        {
            throw new InvalidOperationException("The member already belongs to this bill.");
        }

        Splits.Add(new BillSplit(Id, memberId, emailSnapshot));
    }

    public void RemoveMember(Guid memberId)
    {
        EnsureDraft();
        var split = Splits.SingleOrDefault(item => item.MemberId == memberId)
            ?? throw new InvalidOperationException("The member does not belong to this bill.");
        Splits.Remove(split);
    }

    public void SetSplits(
        IEnumerable<(Guid MemberId, decimal Amount)> allocations,
        BillSplitMethod splitMethod = BillSplitMethod.Equal)
    {
        EnsureDraft();

        var items = allocations.ToArray();
        if (items.Length == 0 || items.Any(item => item.Amount <= 0))
        {
            throw new InvalidOperationException("A bill requires at least one positive split amount.");
        }

        if (items.Select(item => item.MemberId).Distinct().Count() != items.Length)
        {
            throw new InvalidOperationException("A member cannot have more than one split on the same bill.");
        }

        var allocatedTotal = items.Sum(item => decimal.Round(item.Amount, 2, MidpointRounding.AwayFromZero));
        if (allocatedTotal != TotalAmount)
        {
            throw new InvalidOperationException("The split total must equal the bill total.");
        }

        var existingByMember = Splits.ToDictionary(split => split.MemberId);
        if (!existingByMember.Keys.ToHashSet().SetEquals(items.Select(item => item.MemberId)))
        {
            throw new InvalidOperationException("Every bill member requires exactly one allocation.");
        }

        SplitMethod = splitMethod;
        foreach (var item in items)
        {
            existingByMember[item.MemberId].AssignAmount(item.Amount);
        }
    }

    public void Publish(DateTimeOffset publishedAtUtc)
    {
        if (Status != BillStatus.Draft || Splits.Count == 0)
        {
            throw new InvalidOperationException("Only a draft bill with splits can be activated.");
        }

        if (Splits.Any(split => split.Amount <= 0) || Splits.Sum(split => split.Amount) != TotalAmount)
        {
            throw new InvalidOperationException("The assigned amounts must be positive and equal the bill total.");
        }

        if (Splits.Any(split => string.IsNullOrWhiteSpace(split.EmailSnapshot)))
        {
            throw new InvalidOperationException("Every bill member requires an email snapshot before publishing.");
        }

        Status = BillStatus.Published;
        PublishedAtUtc = publishedAtUtc;
    }

    public void Activate() => Publish(DateTimeOffset.UtcNow);

    public void RefreshPaymentStatus(DateTimeOffset? nowUtc = null)
    {
        if (Status == BillStatus.Cancelled || Status == BillStatus.Draft)
        {
            return;
        }

        if (IsFullyPaid)
        {
            Status = BillStatus.Paid;
            return;
        }

        var today = DateOnly.FromDateTime((nowUtc ?? DateTimeOffset.UtcNow).UtcDateTime);
        var isOverdue = DueDate.HasValue && DueDate.Value < today;
        foreach (var split in Splits)
        {
            split.RefreshOverdueStatus(isOverdue);
        }

        Status = isOverdue
            ? BillStatus.Overdue
            : PaidAmount > 0
                ? BillStatus.PartiallyPaid
                : BillStatus.Published;
    }

    public void Cancel(string reason = "Cancelled by owner", DateTimeOffset? cancelledAtUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (Status == BillStatus.Paid || PaidAmount > 0)
        {
            throw new InvalidOperationException("A paid bill requires an adjustment or refund before cancellation.");
        }

        Status = BillStatus.Cancelled;
        CancellationReason = reason.Trim();
        CancelledAtUtc = cancelledAtUtc ?? DateTimeOffset.UtcNow;
        foreach (var split in Splits)
        {
            split.Cancel();
        }
    }

    private void EnsureDraft()
    {
        if (Status != BillStatus.Draft)
        {
            throw new InvalidOperationException("The bill can only be changed while it is in draft status.");
        }
    }
}
