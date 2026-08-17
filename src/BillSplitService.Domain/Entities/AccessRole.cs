using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class AccessRole : AuditableEntity, IAggregateRoot
{
    private AccessRole() { }

    public AccessRole(Guid id, string code, string name, string description, bool isSystem)
    {
        Id = id;
        Code = code;
        Name = name;
        Description = description;
        IsSystem = isSystem;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystem { get; private set; }
    public bool IsActive { get; private set; } = true;
    public ICollection<RolePermission> Permissions { get; private set; } = [];

    public void ReplaceDefaultPermissions(IEnumerable<Permission> permissions)
    {
        Permissions.Clear();
        foreach (Permission permission in permissions.DistinctBy(item => item.Id))
        {
            Permissions.Add(new RolePermission(Id, permission));
        }
    }
}
