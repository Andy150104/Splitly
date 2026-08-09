using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IWebhookInboxRepository : IRepository<WebhookInbox>
{
    Task<bool> ExistsAsync(
        string provider,
        string eventId,
        CancellationToken cancellationToken = default);
}
