namespace BillSplitService.Application.Abstractions.Services;

public interface IConfigStore
{
    Task<IReadOnlyDictionary<string, string>> GetLookupSettingsAsync(CancellationToken cancellationToken = default);
}
