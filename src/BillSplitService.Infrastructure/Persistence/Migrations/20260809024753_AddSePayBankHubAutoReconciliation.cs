using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSePayBankHubAutoReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalReference",
                table: "Payments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "Payments",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentCode",
                table: "BillSplits",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReceivingPaymentAccountId",
                table: "Bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceivingProvider",
                table: "Bills",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceivingProviderBankAccountXid",
                table: "Bills",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MemberPaymentAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProviderBankAccountXid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BankBin = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    BankCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    BankName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccountName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPaymentAccounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberPaymentAccounts_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberPaymentConnections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProviderCompanyXid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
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
                    Provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ProviderTransactionId = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ProviderBankAccountXid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PaymentCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    TransferType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ReferenceCode = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TransactionAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MatchedBillSplitId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentReconciliations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ExternalReference",
                table: "Payments",
                column: "ExternalReference",
                unique: true,
                filter: "\"ExternalReference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BillSplits_PaymentCode",
                table: "BillSplits",
                column: "PaymentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bills_ReceivingPaymentAccountId",
                table: "Bills",
                column: "ReceivingPaymentAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_ReceivingProviderBankAccountXid",
                table: "Bills",
                column: "ReceivingProviderBankAccountXid");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentAccounts_MemberId_IsDefault",
                table: "MemberPaymentAccounts",
                columns: new[] { "MemberId", "IsDefault" });

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentAccounts_MemberId_Provider_ProviderBankAccount~",
                table: "MemberPaymentAccounts",
                columns: new[] { "MemberId", "Provider", "ProviderBankAccountXid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentAccounts_ProviderBankAccountXid",
                table: "MemberPaymentAccounts",
                column: "ProviderBankAccountXid");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberPaymentAccounts");

            migrationBuilder.DropTable(
                name: "MemberPaymentConnections");

            migrationBuilder.DropTable(
                name: "PaymentReconciliations");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ExternalReference",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_BillSplits_PaymentCode",
                table: "BillSplits");

            migrationBuilder.DropIndex(
                name: "IX_Bills_ReceivingPaymentAccountId",
                table: "Bills");

            migrationBuilder.DropIndex(
                name: "IX_Bills_ReceivingProviderBankAccountXid",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "ExternalReference",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PaymentCode",
                table: "BillSplits");

            migrationBuilder.DropColumn(
                name: "ReceivingPaymentAccountId",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "ReceivingProvider",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "ReceivingProviderBankAccountXid",
                table: "Bills");
        }
    }
}
