using BillSplitService.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;
namespace BillSplitService.Infrastructure.Persistence;

internal sealed class DatabaseConfigStore(BillSplitDbContext dbContext) : IConfigStore
{
    public async Task<IReadOnlyDictionary<string, string>> GetLookupSettingsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Configs.AsNoTracking()
            .Where(config => config.Key.StartsWith("BankLookup:") || config.Key.StartsWith("BankAccountLookup:") ||
                config.Key == "VietQr:ClientId" || config.Key == "VietQr:ApiKey")
            .ToDictionaryAsync(config => config.Key, config => config.Value, cancellationToken);
}
