namespace BillSplitService.Domain.Constants;

public static class SystemPermissions
{
    public const string BillsRead = "Bills.Read";
    public const string BillsCreate = "Bills.Create";
    public const string BillsUpdate = "Bills.Update";
    public const string BillsDelete = "Bills.Delete";
    public const string BillsManageMembers = "Bills.ManageMembers";
    public const string BillsCalculate = "Bills.Calculate";
    public const string BillsConfigurePayment = "Bills.ConfigurePayment";
    public const string BillsPublish = "Bills.Publish";
    public const string BillsSendReminders = "Bills.SendReminders";

    public const string GroupsRead = "Groups.Read";
    public const string GroupsCreate = "Groups.Create";
    public const string GroupsDelete = "Groups.Delete";
    public const string GroupsManageMembers = "Groups.ManageMembers";

    public const string PaymentsRead = "Payments.Read";
    public const string PaymentsCreate = "Payments.Create";
    public const string PaymentsRecordManual = "Payments.RecordManual";

    public const string PaymentAccountsRead = "PaymentAccounts.Read";
    public const string PaymentAccountsUpdate = "PaymentAccounts.Update";
    public const string PayoutAccountsRead = "PayoutAccounts.Read";
    public const string PayoutAccountsCreate = "PayoutAccounts.Create";
    public const string PayoutAccountsUpdate = "PayoutAccounts.Update";

    public const string PayoutsRead = "Payouts.Read";
    public const string PayoutsRetry = "Payouts.Retry";
    public const string PayoutsResolve = "Payouts.Resolve";

    public const string SupportRequestsRead = "SupportRequests.Read";
    public const string SupportRequestsUpdate = "SupportRequests.Update";

    public const string UsersRead = "Users.Read";
    public const string UsersUpdateAccess = "Users.UpdateAccess";
    public const string UsersUpdateRole = "Users.UpdateRole";
    public const string UsersReadPermissions = "Users.ReadPermissions";
    public const string UsersUpdatePermissions = "Users.UpdatePermissions";
    public const string PermissionsRead = "Permissions.Read";
    public const string RolesRead = "Roles.Read";

    public const string BanksRead = "Banks.Read";
    public const string SystemConfigure = "System.Configure";

    public static readonly IReadOnlyList<PermissionSeed> All =
    [
        new(Id(1), BillsRead, "Xem hoa don", "Xem danh sach va chi tiet hoa don", "Bills", "Hoa don", 10),
        new(Id(2), BillsCreate, "Tao hoa don", "Tao hoa don moi", "Bills", "Hoa don", 20),
        new(Id(3), BillsUpdate, "Sua hoa don", "Cap nhat thong tin hoa don nhap", "Bills", "Hoa don", 30),
        new(Id(4), BillsDelete, "Huy hoa don", "Huy hoac xoa hoa don", "Bills", "Hoa don", 40),
        new(Id(5), BillsManageMembers, "Quan ly thanh vien hoa don", "Them va xoa thanh vien khoi hoa don", "Bills", "Hoa don", 50),
        new(Id(6), BillsCalculate, "Tinh chia hoa don", "Tinh lai khoan chia cua tung thanh vien", "Bills", "Hoa don", 60),
        new(Id(7), BillsConfigurePayment, "Cau hinh thanh toan hoa don", "Cau hinh tai khoan va VietQR nhan tien", "Bills", "Hoa don", 70),
        new(Id(8), BillsPublish, "Phat hanh hoa don", "Phat hanh hoa don va tao yeu cau thanh toan", "Bills", "Hoa don", 80),
        new(Id(9), BillsSendReminders, "Gui nhac no", "Gui nhac thanh toan cho thanh vien", "Bills", "Hoa don", 90),

        new(Id(10), GroupsRead, "Xem nhom", "Xem danh sach va chi tiet nhom", "Groups", "Nhom chi tieu", 100),
        new(Id(11), GroupsCreate, "Tao nhom", "Tao nhom chi tieu moi", "Groups", "Nhom chi tieu", 110),
        new(Id(12), GroupsDelete, "Dong nhom", "Dong nhom va ngan nghiep vu moi", "Groups", "Nhom chi tieu", 120),
        new(Id(13), GroupsManageMembers, "Quan ly thanh vien nhom", "Them va xoa thanh vien khoi nhom", "Groups", "Nhom chi tieu", 130),

        new(Id(14), PaymentsRead, "Xem thanh toan", "Xem payment order va trang thai thanh toan", "Payments", "Thanh toan", 140),
        new(Id(15), PaymentsCreate, "Tao yeu cau thanh toan", "Tao payment order cho khoan chia", "Payments", "Thanh toan", 150),
        new(Id(16), PaymentsRecordManual, "Ghi nhan thanh toan thu cong", "Xac nhan khoan thanh toan thu cong", "Payments", "Thanh toan", 160),

        new(Id(17), PaymentAccountsRead, "Xem tai khoan thu", "Xem tai khoan ngan hang nhan tien", "PaymentAccounts", "Tai khoan thu", 170),
        new(Id(18), PaymentAccountsUpdate, "Sua tai khoan thu", "Dat tai khoan thu mac dinh", "PaymentAccounts", "Tai khoan thu", 180),
        new(Id(19), PayoutAccountsRead, "Xem tai khoan chi", "Xem tai khoan nhan payout", "PayoutAccounts", "Tai khoan chi", 190),
        new(Id(20), PayoutAccountsCreate, "Tao tai khoan chi", "Them tai khoan nhan payout", "PayoutAccounts", "Tai khoan chi", 200),
        new(Id(21), PayoutAccountsUpdate, "Sua tai khoan chi", "Dat tai khoan chi mac dinh", "PayoutAccounts", "Tai khoan chi", 210),

        new(Id(22), PayoutsRead, "Xem payout", "Xem payout can xu ly thu cong", "Payouts", "Payout", 220),
        new(Id(23), PayoutsRetry, "Thu lai payout", "Gui lai payout bi loi", "Payouts", "Payout", 230),
        new(Id(24), PayoutsResolve, "Xu ly payout thu cong", "Danh dau ket qua payout sau doi soat", "Payouts", "Payout", 240),

        new(Id(25), SupportRequestsRead, "Xem yeu cau ho tro", "Xem danh sach va chi tiet yeu cau ho tro", "Support", "Ho tro khach hang", 250),
        new(Id(26), SupportRequestsUpdate, "Xu ly yeu cau ho tro", "Cap nhat trang thai va ket qua xu ly", "Support", "Ho tro khach hang", 260),

        new(Id(27), UsersRead, "Xem nguoi dung", "Xem danh sach nguoi dung", "Administration", "Quan tri", 270),
        new(Id(28), UsersUpdateAccess, "Cap nhat truy cap", "Khoa hoac mo khoa tai khoan", "Administration", "Quan tri", 280),
        new(Id(29), UsersUpdateRole, "Cap nhat role", "Gan role cho nguoi dung", "Administration", "Quan tri", 290),
        new(Id(30), UsersReadPermissions, "Xem quyen nguoi dung", "Xem role va quyen hieu luc cua nguoi dung", "Administration", "Quan tri", 300),
        new(Id(31), UsersUpdatePermissions, "Cap nhat quyen nguoi dung", "Gan hoac thu hoi privilege chi tiet", "Administration", "Quan tri", 310),
        new(Id(32), PermissionsRead, "Xem catalog privilege", "Xem danh sach privilege cua he thong", "Administration", "Quan tri", 320),
        new(Id(33), RolesRead, "Xem catalog role", "Xem role va quyen mac dinh", "Administration", "Quan tri", 330),

        new(Id(34), BanksRead, "Xem danh sach ngan hang", "Xem danh sach ngan hang VietQR ho tro", "ReferenceData", "Du lieu tham chieu", 340),
        new(Id(35), SystemConfigure, "Cau hinh he thong", "Quan ly cau hinh va email template", "System", "He thong", 350)
    ];

    public static readonly IReadOnlySet<string> UserDefaults = new HashSet<string>(
    [
        BillsRead,
        BillsCreate,
        BillsUpdate,
        BillsDelete,
        BillsManageMembers,
        BillsCalculate,
        BillsConfigurePayment,
        BillsPublish,
        BillsSendReminders,
        GroupsRead,
        GroupsCreate,
        GroupsDelete,
        GroupsManageMembers,
        PaymentsRead,
        PaymentsCreate,
        PaymentsRecordManual,
        PaymentAccountsRead,
        PaymentAccountsUpdate,
        PayoutAccountsRead,
        PayoutAccountsCreate,
        PayoutAccountsUpdate,
        BanksRead
    ],
    StringComparer.OrdinalIgnoreCase);

    private static Guid Id(int value) => Guid.Parse($"20000000-0000-0000-0000-{value:000000000000}");

    public sealed record PermissionSeed(
        Guid Id,
        string Code,
        string Name,
        string Description,
        string GroupCode,
        string GroupName,
        int SortOrder);
}
