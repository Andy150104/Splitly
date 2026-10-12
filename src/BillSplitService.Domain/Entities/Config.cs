using BillSplitService.Domain.Common;
namespace BillSplitService.Domain.Entities;

public sealed class Config : AuditableEntity, IAggregateRoot
{
    private Config() { }
    public Config(string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key.Trim();
        Value = value;
    }
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public void UpdateValue(string value) => Value = value;
}
