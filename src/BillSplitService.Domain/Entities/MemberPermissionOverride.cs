using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class MemberPermissionOverride
{
    private MemberPermissionOverride() { }

    public MemberPermissionOverride(Guid memberId, Guid permissionId, PermissionOverrideEffect effect)
    {
        MemberId = memberId;
        PermissionId = permissionId;
        Effect = effect;
    }

    public MemberPermissionOverride(Guid memberId, Permission permission, PermissionOverrideEffect effect)
        : this(memberId, permission.Id, effect)
    {
        Permission = permission;
    }

    public Guid MemberId { get; private set; }
    public Guid PermissionId { get; private set; }
    public PermissionOverrideEffect Effect { get; private set; }
    public Member Member { get; private set; } = null!;
    public Permission Permission { get; private set; } = null!;
}
