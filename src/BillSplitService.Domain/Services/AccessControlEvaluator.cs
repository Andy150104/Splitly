using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Services;

public static class AccessControlEvaluator
{
    public static IReadOnlySet<string> Calculate(Member member)
        => Calculate(member.Role, member.PermissionOverrides);

    public static IReadOnlySet<string> Calculate(
        AccessRole role,
        IEnumerable<MemberPermissionOverride> permissionOverrides)
    {
        var effective = role.Permissions
            .Where(item => item.Permission.IsActive)
            .Select(item => item.Permission.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (MemberPermissionOverride permissionOverride in permissionOverrides)
        {
            if (!permissionOverride.Permission.IsActive)
            {
                continue;
            }

            if (permissionOverride.Effect == PermissionOverrideEffect.Grant)
            {
                effective.Add(permissionOverride.Permission.Code);
            }
            else
            {
                effective.Remove(permissionOverride.Permission.Code);
            }
        }

        return effective;
    }
}
