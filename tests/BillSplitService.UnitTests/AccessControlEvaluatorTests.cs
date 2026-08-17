using BillSplitService.Domain.Constants;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using BillSplitService.Domain.Services;

namespace BillSplitService.UnitTests;

public sealed class AccessControlEvaluatorTests
{
    [Fact]
    public void Calculate_AppliesRoleDefaultsGrantsAndDenies()
    {
        var billsRead = CreatePermission(SystemPermissions.BillsRead, 1);
        var usersUpdatePermissions = CreatePermission(SystemPermissions.UsersUpdatePermissions, 2);
        var role = new AccessRole(SystemRoles.UserId, SystemRoles.User, "User", "Default user role", true);
        role.ReplaceDefaultPermissions([billsRead]);
        var member = new Member("Test User", "test@example.com");
        member.AssignRole(role);
        member.ReplacePermissionOverrides(
        [
            new MemberPermissionOverride(member.Id, billsRead, PermissionOverrideEffect.Deny),
            new MemberPermissionOverride(member.Id, usersUpdatePermissions, PermissionOverrideEffect.Grant)
        ]);

        IReadOnlySet<string> result = AccessControlEvaluator.Calculate(member);

        Assert.DoesNotContain(SystemPermissions.BillsRead, result);
        Assert.Contains(SystemPermissions.UsersUpdatePermissions, result);
    }

    private static Permission CreatePermission(string code, int sortOrder) =>
        new(Guid.NewGuid(), code, code, code, "Test", "Test", sortOrder);
}
