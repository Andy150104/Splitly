using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class WebhookInboxRepository(BillSplitDbContext dbContext)
    : Repository<WebhookInbox>(dbContext), IWebhookInboxRepository
{
    public Task<bool> ExistsAsync(
        string provider,
        string eventId,
        CancellationToken cancellationToken = default) =>
        DbContext.WebhookInbox.AnyAsync(
            inbox => inbox.Provider == provider && inbox.EventId == eventId,
            cancellationToken);
}
