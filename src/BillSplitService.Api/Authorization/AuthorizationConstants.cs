namespace BillSplitService.Api.Authorization;

public static class AuthorizationConstants
{
    public const string AuthenticatedUserPolicy = "AuthenticatedUser";

    public const string BillsReadPolicy = "Permission:Bills.Read";
    public const string BillsCreatePolicy = "Permission:Bills.Create";
    public const string BillsUpdatePolicy = "Permission:Bills.Update";
    public const string BillsDeletePolicy = "Permission:Bills.Delete";
    public const string BillsManageMembersPolicy = "Permission:Bills.ManageMembers";
    public const string BillsCalculatePolicy = "Permission:Bills.Calculate";
    public const string BillsConfigurePaymentPolicy = "Permission:Bills.ConfigurePayment";
    public const string BillsPublishPolicy = "Permission:Bills.Publish";
    public const string BillsSendRemindersPolicy = "Permission:Bills.SendReminders";

    public const string GroupsReadPolicy = "Permission:Groups.Read";
    public const string GroupsCreatePolicy = "Permission:Groups.Create";
    public const string GroupsDeletePolicy = "Permission:Groups.Delete";
    public const string GroupsManageMembersPolicy = "Permission:Groups.ManageMembers";

    public const string PaymentsReadPolicy = "Permission:Payments.Read";
    public const string PaymentsCreatePolicy = "Permission:Payments.Create";
    public const string PaymentsRecordManualPolicy = "Permission:Payments.RecordManual";
    public const string PaymentAccountsReadPolicy = "Permission:PaymentAccounts.Read";
    public const string PaymentAccountsUpdatePolicy = "Permission:PaymentAccounts.Update";
    public const string PayoutAccountsReadPolicy = "Permission:PayoutAccounts.Read";
    public const string PayoutAccountsCreatePolicy = "Permission:PayoutAccounts.Create";
    public const string PayoutAccountsUpdatePolicy = "Permission:PayoutAccounts.Update";

    public const string PayoutsReadPolicy = "Permission:Payouts.Read";
    public const string PayoutsRetryPolicy = "Permission:Payouts.Retry";
    public const string PayoutsResolvePolicy = "Permission:Payouts.Resolve";

    public const string SupportRequestsReadPolicy = "Permission:SupportRequests.Read";
    public const string SupportRequestsUpdatePolicy = "Permission:SupportRequests.Update";

    public const string UsersReadPolicy = "Permission:Users.Read";
    public const string UsersUpdateAccessPolicy = "Permission:Users.UpdateAccess";
    public const string UsersUpdateRolePolicy = "Permission:Users.UpdateRole";
    public const string UsersReadPermissionsPolicy = "Permission:Users.ReadPermissions";
    public const string UsersUpdatePermissionsPolicy = "Permission:Users.UpdatePermissions";
    public const string PermissionsReadPolicy = "Permission:Permissions.Read";
    public const string RolesReadPolicy = "Permission:Roles.Read";

    public const string BanksReadPolicy = "Permission:Banks.Read";
    public const string SystemConfigurePolicy = "Permission:System.Configure";

    public static string ForPermission(string permissionCode) => $"Permission:{permissionCode}";
}
