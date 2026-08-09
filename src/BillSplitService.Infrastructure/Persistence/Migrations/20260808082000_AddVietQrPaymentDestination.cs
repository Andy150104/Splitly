using BillSplitService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BillSplitService.Infrastructure.Persistence.Migrations;

[DbContext(typeof(BillSplitDbContext))]
[Migration("20260808082000_AddVietQrPaymentDestination")]
public partial class AddVietQrPaymentDestination : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PaymentAccountName",
            table: "Bills",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentAccountNumber",
            table: "Bills",
            type: "character varying(19)",
            maxLength: 19,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentBankBin",
            table: "Bills",
            type: "character varying(6)",
            maxLength: 6,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentBankName",
            table: "Bills",
            type: "character varying(150)",
            maxLength: 150,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PaymentAccountName", table: "Bills");
        migrationBuilder.DropColumn(name: "PaymentAccountNumber", table: "Bills");
        migrationBuilder.DropColumn(name: "PaymentBankBin", table: "Bills");
        migrationBuilder.DropColumn(name: "PaymentBankName", table: "Bills");
    }
}
