using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSePayFieldsFromEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_ExternalReference",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_MemberPaymentAccounts_MemberId_Provider_ProviderBankAccount~",
                table: "MemberPaymentAccounts");

            migrationBuilder.DropIndex(
                name: "IX_MemberPaymentAccounts_ProviderBankAccountXid",
                table: "MemberPaymentAccounts");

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
                name: "Provider",
                table: "MemberPaymentAccounts");

            migrationBuilder.DropColumn(
                name: "ProviderBankAccountXid",
                table: "MemberPaymentAccounts");

            migrationBuilder.DropColumn(
                name: "ReceivingProvider",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "ReceivingProviderBankAccountXid",
                table: "Bills");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPaymentAccounts_MemberId_AccountNumber_BankBin",
                table: "MemberPaymentAccounts",
                columns: new[] { "MemberId", "AccountNumber", "BankBin" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MemberPaymentAccounts_MemberId_AccountNumber_BankBin",
                table: "MemberPaymentAccounts");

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
                name: "Provider",
                table: "MemberPaymentAccounts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProviderBankAccountXid",
                table: "MemberPaymentAccounts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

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

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ExternalReference",
                table: "Payments",
                column: "ExternalReference",
                unique: true,
                filter: "\"ExternalReference\" IS NOT NULL");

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
                name: "IX_Bills_ReceivingProviderBankAccountXid",
                table: "Bills",
                column: "ReceivingProviderBankAccountXid");
        }
    }
}
