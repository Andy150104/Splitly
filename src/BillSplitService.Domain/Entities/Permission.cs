using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class Permission : BaseEntity, IAggregateRoot
{
    private Permission() { }

    public Permission(Guid id, string code, string name, string description, string groupCode, string groupName, int sortOrder)
    {
        Id = id;
        Code = code;
        Name = name;
        Description = description;
        GroupCode = groupCode;
        GroupName = groupName;
        SortOrder = sortOrder;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string GroupCode { get; private set; } = string.Empty;
    public string GroupName { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}
