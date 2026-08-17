using BillSplitService.Domain.Constants;

namespace BillSplitService.UnitTests;

public sealed class SystemPermissionsTests
{
    [Fact]
    public void Catalog_HasUniqueGranularPermissionsAndValidUserDefaults()
    {
        string[] codes = SystemPermissions.All.Select(permission => permission.Code).ToArray();
        Guid[] ids = SystemPermissions.All.Select(permission => permission.Id).ToArray();

        Assert.Equal(35, codes.Length);
        Assert.Equal(codes.Length, codes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.All(SystemPermissions.UserDefaults, code => Assert.Contains(code, codes));
        Assert.DoesNotContain("Bills.Write", codes);
        Assert.DoesNotContain("Groups.Manage", codes);
        Assert.DoesNotContain("Users.Manage", codes);
    }
}
