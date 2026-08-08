namespace BillSplitService.Domain.Common;

public abstract class AuditableEntity : BaseEntity
{
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public void MarkUpdated(DateTimeOffset occurredAtUtc)
    {
        UpdatedAtUtc = occurredAtUtc;
    }
}
