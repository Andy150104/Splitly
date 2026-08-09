using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class WebhookInbox : BaseEntity, IAggregateRoot
{
    private WebhookInbox()
    {
    }

    public WebhookInbox(string provider, string eventId, DateTimeOffset receivedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventId);

        Provider = provider.Trim();
        EventId = eventId.Trim();
        ReceivedAtUtc = receivedAtUtc;
    }

    public string Provider { get; private set; } = string.Empty;
    public string EventId { get; private set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; private set; }
}
