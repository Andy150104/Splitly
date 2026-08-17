namespace BillSplitService.Domain.Constants;

public static class SystemRoles
{
    public static readonly Guid UserId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid AdministratorId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    public const string User = "User";
    public const string Administrator = "Administrator";
}
