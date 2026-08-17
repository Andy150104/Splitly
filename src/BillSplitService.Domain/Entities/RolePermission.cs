namespace BillSplitService.Domain.Entities;

public sealed class RolePermission
{
    private RolePermission() { }

    public RolePermission(Guid roleId, Guid permissionId)
    {
        RoleId = roleId;
        PermissionId = permissionId;
    }

    public RolePermission(Guid roleId, Permission permission)
        : this(roleId, permission.Id)
    {
        Permission = permission;
    }

    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public AccessRole Role { get; private set; } = null!;
    public Permission Permission { get; private set; } = null!;
}
