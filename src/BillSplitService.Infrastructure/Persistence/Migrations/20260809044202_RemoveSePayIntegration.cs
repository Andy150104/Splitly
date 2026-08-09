using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSePayIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberPaymentConnections");

            migrationBuilder.DropTable(
                name: "PaymentReconciliations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MemberPaymentConnections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProviderCompanyXid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPaymentConnections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPaymentConnections_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentReconciliations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MatchedBillSplitId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaymentCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProviderBankAccountXid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProviderTransactionId = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ReferenceCode = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TransactionAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TransferType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentReconciliations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentConnections_MemberId_Provider",
                table: "MemberPaymentConnections",
                columns: new[] { "MemberId", "Provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentConnections_ProviderCompanyXid",
                table: "MemberPaymentConnections",
                column: "ProviderCompanyXid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReconciliations_MatchedBillSplitId",
                table: "PaymentReconciliations",
                column: "MatchedBillSplitId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReconciliations_PaymentCode",
                table: "PaymentReconciliations",
                column: "PaymentCode");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReconciliations_Provider_ProviderTransactionId",
                table: "PaymentReconciliations",
                columns: new[] { "Provider", "ProviderTransactionId" },
                unique: true);
        }
    }
}
