using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class SupportRequest : AuditableEntity, IAggregateRoot
{
    private SupportRequest()
    {
    }

    public SupportRequest(
        Guid? memberId,
        string contactEmail,
        SupportRequestType type,
        Guid? billId,
        Guid? paymentOrderId,
        string description,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contactEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        MemberId = memberId;
        ContactEmail = contactEmail.Trim().ToLowerInvariant();
        Type = type;
        BillId = billId;
        PaymentOrderId = paymentOrderId;
        Description = description.Trim();
        Status = SupportRequestStatus.Pending;
    }

    public Guid? MemberId { get; private set; }
    public string ContactEmail { get; private set; } = string.Empty;
    public SupportRequestType Type { get; private set; }
    public Guid? BillId { get; private set; }
    public Guid? PaymentOrderId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public SupportRequestStatus Status { get; private set; }
    public string? ResolutionNote { get; private set; }
    public Guid? ResolvedByMemberId { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public Member? Member { get; private set; }
    public Bill? Bill { get; private set; }
    public PaymentOrder? PaymentOrder { get; private set; }
    public Member? ResolvedByMember { get; private set; }

    public void UpdateStatus(
        SupportRequestStatus status,
        string? resolutionNote,
        Guid resolvedByMemberId,
        DateTimeOffset resolvedAtUtc)
    {
        Status = status;
        ResolutionNote = string.IsNullOrWhiteSpace(resolutionNote) ? null : resolutionNote.Trim();
        ResolvedByMemberId = resolvedByMemberId;
        ResolvedAtUtc = resolvedAtUtc;
    }
}
