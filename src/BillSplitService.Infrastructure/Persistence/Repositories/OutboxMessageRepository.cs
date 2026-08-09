using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class OutboxMessageRepository(BillSplitDbContext dbContext)
    : Repository<OutboxMessage>(dbContext), IOutboxMessageRepository
{
    public async Task<IReadOnlyCollection<OutboxMessage>> GetUnprocessedAsync(
        int batchSize = 10,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.OutboxMessages
            .Where(message => message.ProcessedAtUtc == null)
            .OrderBy(message => message.CreatedAtUtc)
            .Take(batchSize)
            .ToArrayAsync(cancellationToken);
    }
}
