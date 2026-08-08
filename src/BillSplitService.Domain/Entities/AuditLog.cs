using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class AuditLog : BaseEntity, IAggregateRoot
{
    private AuditLog()
    {
    }

    public AuditLog(
        Guid? actorMemberId,
        string action,
        string entityType,
        Guid entityId,
        DateTimeOffset occurredAtUtc,
        string? oldValue = null,
        string? newValue = null,
        string? traceId = null)
    {
        ActorMemberId = actorMemberId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        OccurredAtUtc = occurredAtUtc;
        OldValue = oldValue;
        NewValue = newValue;
        TraceId = traceId;
    }

    public Guid? ActorMemberId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public string? TraceId { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    public void AttachRequestContext(string? traceId, string? ipAddress, string? userAgent)
    {
        TraceId ??= traceId;
        IpAddress ??= ipAddress;
        UserAgent ??= userAgent;
    }
}
