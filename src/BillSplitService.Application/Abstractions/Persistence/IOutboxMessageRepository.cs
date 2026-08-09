using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IOutboxMessageRepository : IRepository<OutboxMessage>
{
    Task<IReadOnlyCollection<OutboxMessage>> GetUnprocessedAsync(
        int batchSize = 10,
        CancellationToken cancellationToken = default);
}
