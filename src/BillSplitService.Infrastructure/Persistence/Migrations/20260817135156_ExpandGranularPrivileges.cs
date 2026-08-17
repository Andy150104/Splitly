using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandGranularPrivileges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TEMP TABLE "OldSystemPermissionOverrides" ON COMMIT DROP AS
                SELECT item."MemberId", permission."Code" AS "OldCode", item."Effect"
                FROM "MemberPermissionOverrides" item
                INNER JOIN "Permissions" permission ON permission."Id" = item."PermissionId"
                WHERE permission."Code" IN (
                    'Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage',
                    'Payments.Record', 'Payouts.Review', 'SupportRequests.Manage',
                    'Users.Manage', 'System.Configure');

                DELETE FROM "MemberPermissionOverrides"
                WHERE "PermissionId" IN (
                    SELECT "Id" FROM "Permissions" WHERE "Code" IN (
                        'Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage',
                        'Payments.Record', 'Payouts.Review', 'SupportRequests.Manage',
                        'Users.Manage', 'System.Configure'));

                DELETE FROM "RolePermissions"
                WHERE "PermissionId" IN (
                    SELECT "Id" FROM "Permissions" WHERE "Code" IN (
                        'Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage',
                        'Payments.Record', 'Payouts.Review', 'SupportRequests.Manage',
                        'Users.Manage', 'System.Configure'));

                DELETE FROM "Permissions" WHERE "Code" IN (
                    'Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage',
                    'Payments.Record', 'Payouts.Review', 'SupportRequests.Manage',
                    'Users.Manage', 'System.Configure');

                INSERT INTO "Permissions"
                    ("Id", "Code", "Name", "Description", "GroupCode", "GroupName", "SortOrder", "IsActive")
                VALUES
                    ('20000000-0000-0000-0000-000000000001', 'Bills.Read', 'Xem hoa don', 'Xem danh sach va chi tiet hoa don', 'Bills', 'Hoa don', 10, TRUE),
                    ('20000000-0000-0000-0000-000000000002', 'Bills.Create', 'Tao hoa don', 'Tao hoa don moi', 'Bills', 'Hoa don', 20, TRUE),
                    ('20000000-0000-0000-0000-000000000003', 'Bills.Update', 'Sua hoa don', 'Cap nhat thong tin hoa don nhap', 'Bills', 'Hoa don', 30, TRUE),
                    ('20000000-0000-0000-0000-000000000004', 'Bills.Delete', 'Huy hoa don', 'Huy hoac xoa hoa don', 'Bills', 'Hoa don', 40, TRUE),
                    ('20000000-0000-0000-0000-000000000005', 'Bills.ManageMembers', 'Quan ly thanh vien hoa don', 'Them va xoa thanh vien khoi hoa don', 'Bills', 'Hoa don', 50, TRUE),
                    ('20000000-0000-0000-0000-000000000006', 'Bills.Calculate', 'Tinh chia hoa don', 'Tinh lai khoan chia cua tung thanh vien', 'Bills', 'Hoa don', 60, TRUE),
                    ('20000000-0000-0000-0000-000000000007', 'Bills.ConfigurePayment', 'Cau hinh thanh toan hoa don', 'Cau hinh tai khoan va VietQR nhan tien', 'Bills', 'Hoa don', 70, TRUE),
                    ('20000000-0000-0000-0000-000000000008', 'Bills.Publish', 'Phat hanh hoa don', 'Phat hanh hoa don va tao yeu cau thanh toan', 'Bills', 'Hoa don', 80, TRUE),
                    ('20000000-0000-0000-0000-000000000009', 'Bills.SendReminders', 'Gui nhac no', 'Gui nhac thanh toan cho thanh vien', 'Bills', 'Hoa don', 90, TRUE),
                    ('20000000-0000-0000-0000-000000000010', 'Groups.Read', 'Xem nhom', 'Xem danh sach va chi tiet nhom', 'Groups', 'Nhom chi tieu', 100, TRUE),
                    ('20000000-0000-0000-0000-000000000011', 'Groups.Create', 'Tao nhom', 'Tao nhom chi tieu moi', 'Groups', 'Nhom chi tieu', 110, TRUE),
                    ('20000000-0000-0000-0000-000000000012', 'Groups.Delete', 'Dong nhom', 'Dong nhom va ngan nghiep vu moi', 'Groups', 'Nhom chi tieu', 120, TRUE),
                    ('20000000-0000-0000-0000-000000000013', 'Groups.ManageMembers', 'Quan ly thanh vien nhom', 'Them va xoa thanh vien khoi nhom', 'Groups', 'Nhom chi tieu', 130, TRUE),
                    ('20000000-0000-0000-0000-000000000014', 'Payments.Read', 'Xem thanh toan', 'Xem payment order va trang thai thanh toan', 'Payments', 'Thanh toan', 140, TRUE),
                    ('20000000-0000-0000-0000-000000000015', 'Payments.Create', 'Tao yeu cau thanh toan', 'Tao payment order cho khoan chia', 'Payments', 'Thanh toan', 150, TRUE),
                    ('20000000-0000-0000-0000-000000000016', 'Payments.RecordManual', 'Ghi nhan thanh toan thu cong', 'Xac nhan khoan thanh toan thu cong', 'Payments', 'Thanh toan', 160, TRUE),
                    ('20000000-0000-0000-0000-000000000017', 'PaymentAccounts.Read', 'Xem tai khoan thu', 'Xem tai khoan ngan hang nhan tien', 'PaymentAccounts', 'Tai khoan thu', 170, TRUE),
                    ('20000000-0000-0000-0000-000000000018', 'PaymentAccounts.Update', 'Sua tai khoan thu', 'Dat tai khoan thu mac dinh', 'PaymentAccounts', 'Tai khoan thu', 180, TRUE),
                    ('20000000-0000-0000-0000-000000000019', 'PayoutAccounts.Read', 'Xem tai khoan chi', 'Xem tai khoan nhan payout', 'PayoutAccounts', 'Tai khoan chi', 190, TRUE),
                    ('20000000-0000-0000-0000-000000000020', 'PayoutAccounts.Create', 'Tao tai khoan chi', 'Them tai khoan nhan payout', 'PayoutAccounts', 'Tai khoan chi', 200, TRUE),
                    ('20000000-0000-0000-0000-000000000021', 'PayoutAccounts.Update', 'Sua tai khoan chi', 'Dat tai khoan chi mac dinh', 'PayoutAccounts', 'Tai khoan chi', 210, TRUE),
                    ('20000000-0000-0000-0000-000000000022', 'Payouts.Read', 'Xem payout', 'Xem payout can xu ly thu cong', 'Payouts', 'Payout', 220, TRUE),
                    ('20000000-0000-0000-0000-000000000023', 'Payouts.Retry', 'Thu lai payout', 'Gui lai payout bi loi', 'Payouts', 'Payout', 230, TRUE),
                    ('20000000-0000-0000-0000-000000000024', 'Payouts.Resolve', 'Xu ly payout thu cong', 'Danh dau ket qua payout sau doi soat', 'Payouts', 'Payout', 240, TRUE),
                    ('20000000-0000-0000-0000-000000000025', 'SupportRequests.Read', 'Xem yeu cau ho tro', 'Xem danh sach va chi tiet yeu cau ho tro', 'Support', 'Ho tro khach hang', 250, TRUE),
                    ('20000000-0000-0000-0000-000000000026', 'SupportRequests.Update', 'Xu ly yeu cau ho tro', 'Cap nhat trang thai va ket qua xu ly', 'Support', 'Ho tro khach hang', 260, TRUE),
                    ('20000000-0000-0000-0000-000000000027', 'Users.Read', 'Xem nguoi dung', 'Xem danh sach nguoi dung', 'Administration', 'Quan tri', 270, TRUE),
                    ('20000000-0000-0000-0000-000000000028', 'Users.UpdateAccess', 'Cap nhat truy cap', 'Khoa hoac mo khoa tai khoan', 'Administration', 'Quan tri', 280, TRUE),
                    ('20000000-0000-0000-0000-000000000029', 'Users.UpdateRole', 'Cap nhat role', 'Gan role cho nguoi dung', 'Administration', 'Quan tri', 290, TRUE),
                    ('20000000-0000-0000-0000-000000000030', 'Users.ReadPermissions', 'Xem quyen nguoi dung', 'Xem role va quyen hieu luc cua nguoi dung', 'Administration', 'Quan tri', 300, TRUE),
                    ('20000000-0000-0000-0000-000000000031', 'Users.UpdatePermissions', 'Cap nhat quyen nguoi dung', 'Gan hoac thu hoi privilege chi tiet', 'Administration', 'Quan tri', 310, TRUE),
                    ('20000000-0000-0000-0000-000000000032', 'Permissions.Read', 'Xem catalog privilege', 'Xem danh sach privilege cua he thong', 'Administration', 'Quan tri', 320, TRUE),
                    ('20000000-0000-0000-0000-000000000033', 'Roles.Read', 'Xem catalog role', 'Xem role va quyen mac dinh', 'Administration', 'Quan tri', 330, TRUE),
                    ('20000000-0000-0000-0000-000000000034', 'Banks.Read', 'Xem danh sach ngan hang', 'Xem danh sach ngan hang VietQR ho tro', 'ReferenceData', 'Du lieu tham chieu', 340, TRUE),
                    ('20000000-0000-0000-0000-000000000035', 'System.Configure', 'Cau hinh he thong', 'Quan ly cau hinh va email template', 'System', 'He thong', 350, TRUE);

                INSERT INTO "RolePermissions" ("RoleId", "PermissionId")
                SELECT '10000000-0000-0000-0000-000000000002'::uuid, permission."Id"
                FROM "Permissions" permission
                WHERE permission."Id"::text LIKE '20000000-0000-0000-0000-%'
                ON CONFLICT DO NOTHING;

                INSERT INTO "RolePermissions" ("RoleId", "PermissionId")
                SELECT '10000000-0000-0000-0000-000000000001'::uuid, permission."Id"
                FROM "Permissions" permission
                WHERE permission."Code" IN (
                    'Bills.Read', 'Bills.Create', 'Bills.Update', 'Bills.Delete',
                    'Bills.ManageMembers', 'Bills.Calculate', 'Bills.ConfigurePayment',
                    'Bills.Publish', 'Bills.SendReminders',
                    'Groups.Read', 'Groups.Create', 'Groups.Delete', 'Groups.ManageMembers',
                    'Payments.Read', 'Payments.Create', 'Payments.RecordManual',
                    'PaymentAccounts.Read', 'PaymentAccounts.Update',
                    'PayoutAccounts.Read', 'PayoutAccounts.Create', 'PayoutAccounts.Update',
                    'Banks.Read')
                ON CONFLICT DO NOTHING;

                WITH mapping("OldCode", "NewCode") AS (
                    VALUES
                        ('Bills.Read', 'Bills.Read'),
                        ('Bills.Write', 'Bills.Create'),
                        ('Bills.Write', 'Bills.Update'),
                        ('Bills.Write', 'Bills.ManageMembers'),
                        ('Bills.Write', 'Bills.Calculate'),
                        ('Bills.Write', 'Bills.ConfigurePayment'),
                        ('Bills.Write', 'Bills.Publish'),
                        ('Bills.Write', 'Bills.SendReminders'),
                        ('Bills.Delete', 'Bills.Delete'),
                        ('Groups.Manage', 'Groups.Read'),
                        ('Groups.Manage', 'Groups.Create'),
                        ('Groups.Manage', 'Groups.Delete'),
                        ('Groups.Manage', 'Groups.ManageMembers'),
                        ('Payments.Record', 'Payments.RecordManual'),
                        ('Payouts.Review', 'Payouts.Read'),
                        ('Payouts.Review', 'Payouts.Retry'),
                        ('Payouts.Review', 'Payouts.Resolve'),
                        ('SupportRequests.Manage', 'SupportRequests.Read'),
                        ('SupportRequests.Manage', 'SupportRequests.Update'),
                        ('Users.Manage', 'Users.Read'),
                        ('Users.Manage', 'Users.UpdateAccess'),
                        ('Users.Manage', 'Users.UpdateRole'),
                        ('Users.Manage', 'Users.ReadPermissions'),
                        ('Users.Manage', 'Users.UpdatePermissions'),
                        ('Users.Manage', 'Permissions.Read'),
                        ('Users.Manage', 'Roles.Read'),
                        ('System.Configure', 'System.Configure')
                )
                INSERT INTO "MemberPermissionOverrides" ("MemberId", "PermissionId", "Effect")
                SELECT DISTINCT source."MemberId", permission."Id", source."Effect"
                FROM "OldSystemPermissionOverrides" source
                INNER JOIN mapping ON mapping."OldCode" = source."OldCode"
                INNER JOIN "Permissions" permission ON permission."Code" = mapping."NewCode"
                ON CONFLICT ("MemberId", "PermissionId") DO UPDATE SET "Effect" = EXCLUDED."Effect";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TEMP TABLE "GranularSystemPermissionOverrides" ON COMMIT DROP AS
                SELECT item."MemberId", permission."Code" AS "NewCode", item."Effect"
                FROM "MemberPermissionOverrides" item
                INNER JOIN "Permissions" permission ON permission."Id" = item."PermissionId"
                WHERE permission."Id"::text LIKE '20000000-0000-0000-0000-%';

                DELETE FROM "MemberPermissionOverrides"
                WHERE "PermissionId" IN (
                    SELECT "Id" FROM "Permissions"
                    WHERE "Id"::text LIKE '20000000-0000-0000-0000-%');

                DELETE FROM "RolePermissions"
                WHERE "PermissionId" IN (
                    SELECT "Id" FROM "Permissions"
                    WHERE "Id"::text LIKE '20000000-0000-0000-0000-%');

                DELETE FROM "Permissions"
                WHERE "Id"::text LIKE '20000000-0000-0000-0000-%';

                INSERT INTO "Permissions"
                    ("Id", "Code", "Name", "Description", "GroupCode", "GroupName", "SortOrder", "IsActive")
                VALUES
                    ('20000000-0000-0000-0000-000000000001', 'Bills.Read', 'Xem hoa don', 'Xem danh sach va chi tiet hoa don', 'Bills', 'Hoa don', 10, TRUE),
                    ('20000000-0000-0000-0000-000000000002', 'Bills.Write', 'Quan ly hoa don', 'Tao moi va chinh sua hoa don', 'Bills', 'Hoa don', 20, TRUE),
                    ('20000000-0000-0000-0000-000000000003', 'Bills.Delete', 'Huy hoa don', 'Huy va xoa hoa don', 'Bills', 'Hoa don', 30, TRUE),
                    ('20000000-0000-0000-0000-000000000004', 'Groups.Manage', 'Quan ly nhom', 'Quan ly nhom chi tieu va thanh vien nhom', 'Groups', 'Nhom chi tieu', 40, TRUE),
                    ('20000000-0000-0000-0000-000000000005', 'Payments.Record', 'Ghi nhan thanh toan', 'Ghi nhan thanh toan thu cong', 'Payments', 'Thanh toan', 50, TRUE),
                    ('20000000-0000-0000-0000-000000000006', 'Payouts.Review', 'Duyet payout', 'Duyet va xu ly giai ngan payout', 'Payments', 'Thanh toan', 60, TRUE),
                    ('20000000-0000-0000-0000-000000000007', 'SupportRequests.Manage', 'Quan ly ho tro', 'Tiep nhan va xu ly yeu cau ho tro', 'Support', 'Ho tro khach hang', 70, TRUE),
                    ('20000000-0000-0000-0000-000000000008', 'Users.Manage', 'Quan ly nguoi dung', 'Quan ly role va privilege cua nguoi dung', 'Administration', 'Quan tri', 80, TRUE),
                    ('20000000-0000-0000-0000-000000000009', 'System.Configure', 'Cau hinh he thong', 'Quan ly cau hinh va email template', 'System', 'He thong', 90, TRUE);

                INSERT INTO "RolePermissions" ("RoleId", "PermissionId")
                SELECT '10000000-0000-0000-0000-000000000002'::uuid, permission."Id"
                FROM "Permissions" permission
                WHERE permission."Id"::text LIKE '20000000-0000-0000-0000-%'
                ON CONFLICT DO NOTHING;

                INSERT INTO "RolePermissions" ("RoleId", "PermissionId")
                SELECT '10000000-0000-0000-0000-000000000001'::uuid, permission."Id"
                FROM "Permissions" permission
                WHERE permission."Code" IN (
                    'Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage', 'Payments.Record')
                ON CONFLICT DO NOTHING;

                WITH mapping("NewCode", "OldCode") AS (
                    VALUES
                        ('Bills.Read', 'Bills.Read'),
                        ('Bills.Create', 'Bills.Write'),
                        ('Bills.Update', 'Bills.Write'),
                        ('Bills.ManageMembers', 'Bills.Write'),
                        ('Bills.Calculate', 'Bills.Write'),
                        ('Bills.ConfigurePayment', 'Bills.Write'),
                        ('Bills.Publish', 'Bills.Write'),
                        ('Bills.SendReminders', 'Bills.Write'),
                        ('Bills.Delete', 'Bills.Delete'),
                        ('Groups.Read', 'Groups.Manage'),
                        ('Groups.Create', 'Groups.Manage'),
                        ('Groups.Delete', 'Groups.Manage'),
                        ('Groups.ManageMembers', 'Groups.Manage'),
                        ('Payments.RecordManual', 'Payments.Record'),
                        ('Payouts.Read', 'Payouts.Review'),
                        ('Payouts.Retry', 'Payouts.Review'),
                        ('Payouts.Resolve', 'Payouts.Review'),
                        ('SupportRequests.Read', 'SupportRequests.Manage'),
                        ('SupportRequests.Update', 'SupportRequests.Manage'),
                        ('Users.Read', 'Users.Manage'),
                        ('Users.UpdateAccess', 'Users.Manage'),
                        ('Users.UpdateRole', 'Users.Manage'),
                        ('Users.ReadPermissions', 'Users.Manage'),
                        ('Users.UpdatePermissions', 'Users.Manage'),
                        ('Permissions.Read', 'Users.Manage'),
                        ('Roles.Read', 'Users.Manage'),
                        ('System.Configure', 'System.Configure')
                ), collapsed AS (
                    SELECT source."MemberId", mapping."OldCode",
                        CASE WHEN bool_or(source."Effect" = 'Deny') THEN 'Deny' ELSE 'Grant' END AS "Effect"
                    FROM "GranularSystemPermissionOverrides" source
                    INNER JOIN mapping ON mapping."NewCode" = source."NewCode"
                    GROUP BY source."MemberId", mapping."OldCode"
                )
                INSERT INTO "MemberPermissionOverrides" ("MemberId", "PermissionId", "Effect")
                SELECT collapsed."MemberId", permission."Id", collapsed."Effect"
                FROM collapsed
                INNER JOIN "Permissions" permission ON permission."Code" = collapsed."OldCode"
                ON CONFLICT ("MemberId", "PermissionId") DO UPDATE SET "Effect" = EXCLUDED."Effect";
                """);
        }
    }
}
