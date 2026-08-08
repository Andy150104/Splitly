using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class EmailJob : BaseEntity, IAggregateRoot
{
    private EmailJob()
    {
    }

    public EmailJob(
        string recipient,
        EmailJobType type,
        string relatedEntityType,
        Guid relatedEntityId,
        DateTimeOffset createdAtUtc)
    {
        Recipient = recipient.Trim().ToLowerInvariant();
        Type = type;
        RelatedEntityType = relatedEntityType;
        RelatedEntityId = relatedEntityId;
        CreatedAtUtc = createdAtUtc;
    }

    public string Recipient { get; private set; } = string.Empty;
    public EmailJobType Type { get; private set; }
    public EmailJobStatus Status { get; private set; } = EmailJobStatus.Pending;
    public string RelatedEntityType { get; private set; } = string.Empty;
    public Guid RelatedEntityId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? SentAtUtc { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? FailureReason { get; private set; }

    public void MarkProcessing() => Status = EmailJobStatus.Processing;

    public void MarkSent(DateTimeOffset sentAtUtc)
    {
        Status = EmailJobStatus.Sent;
        SentAtUtc = sentAtUtc;
        FailureReason = null;
        NextAttemptAtUtc = null;
    }

    public void MarkFailed(string sanitizedReason, DateTimeOffset failedAtUtc)
    {
        RetryCount++;
        FailureReason = sanitizedReason.Length > 1000 ? sanitizedReason[..1000] : sanitizedReason;
        if (RetryCount >= 5)
        {
            Status = EmailJobStatus.Failed;
            NextAttemptAtUtc = null;
            return;
        }

        Status = EmailJobStatus.Pending;
        NextAttemptAtUtc = failedAtUtc.AddMinutes(Math.Pow(2, RetryCount));
    }
}
