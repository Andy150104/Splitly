using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseBackedRbac : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "Members",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccessRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsSystem = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccessRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Permissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    GroupCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GroupName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MemberPermissionOverrides",
                columns: table => new
                {
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Effect = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPermissionOverrides", x => new { x.MemberId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_MemberPermissionOverrides_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MemberPermissionOverrides_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermissions_AccessRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AccessRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RolePermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Members_RoleId",
                table: "Members",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AccessRoles_Code",
                table: "AccessRoles",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberPermissionOverrides_PermissionId",
                table: "MemberPermissionOverrides",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_Code",
                table: "Permissions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_GroupCode_SortOrder",
                table: "Permissions",
                columns: new[] { "GroupCode", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_PermissionId",
                table: "RolePermissions",
                column: "PermissionId");

            migrationBuilder.Sql("""
                INSERT INTO "AccessRoles" ("Id", "Code", "Name", "Description", "IsSystem", "IsActive", "CreatedAtUtc") VALUES
                ('10000000-0000-0000-0000-000000000001', 'User', 'User', 'Nguoi dung thong thuong', TRUE, TRUE, TIMESTAMPTZ '2026-08-16 00:00:00+00'),
                ('10000000-0000-0000-0000-000000000002', 'Administrator', 'Administrator', 'Quan tri he thong', TRUE, TRUE, TIMESTAMPTZ '2026-08-16 00:00:00+00');

                INSERT INTO "Permissions" ("Id", "Code", "Name", "Description", "GroupCode", "GroupName", "SortOrder", "IsActive") VALUES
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
                SELECT '10000000-0000-0000-0000-000000000002'::uuid, "Id" FROM "Permissions";

                INSERT INTO "RolePermissions" ("RoleId", "PermissionId")
                SELECT '10000000-0000-0000-0000-000000000001'::uuid, "Id"
                FROM "Permissions" WHERE "Code" IN ('Bills.Read', 'Bills.Write', 'Bills.Delete', 'Groups.Manage', 'Payments.Record');

                UPDATE "Members"
                SET "RoleId" = CASE
                    WHEN "Role" = 'Administrator' THEN '10000000-0000-0000-0000-000000000002'::uuid
                    ELSE '10000000-0000-0000-0000-000000000001'::uuid
                END;

                INSERT INTO "MemberPermissionOverrides" ("MemberId", "PermissionId", "Effect")
                SELECT member."Id", permission."Id", 'Grant'
                FROM "Members" member
                CROSS JOIN LATERAL unnest(member."CustomPermissions") permission_code
                INNER JOIN "Permissions" permission ON permission."Code" = permission_code
                ON CONFLICT DO NOTHING;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "RoleId",
                table: "Members",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_AccessRoles_RoleId",
                table: "Members",
                column: "RoleId",
                principalTable: "AccessRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropColumn(name: "CustomPermissions", table: "Members");
            migrationBuilder.DropColumn(name: "Role", table: "Members");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "CustomPermissions",
                table: "Members",
                type: "text[]",
                nullable: false,
                defaultValueSql: "ARRAY[]::text[]");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Members",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "User");

            migrationBuilder.Sql("""
                UPDATE "Members" member
                SET "Role" = role."Code"
                FROM "AccessRoles" role
                WHERE member."RoleId" = role."Id";

                UPDATE "Members" member
                SET "CustomPermissions" = source.codes
                FROM (
                    SELECT item."MemberId", array_agg(permission."Code" ORDER BY permission."Code") AS codes
                    FROM "MemberPermissionOverrides" item
                    INNER JOIN "Permissions" permission ON permission."Id" = item."PermissionId"
                    WHERE item."Effect" = 'Grant'
                    GROUP BY item."MemberId"
                ) source
                WHERE member."Id" = source."MemberId";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Members_AccessRoles_RoleId",
                table: "Members");

            migrationBuilder.DropTable(
                name: "MemberPermissionOverrides");

            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "AccessRoles");

            migrationBuilder.DropTable(
                name: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Members_RoleId",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "Members");

        }
    }
}
