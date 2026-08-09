using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.ToTable("Bills");
        builder.HasKey(bill => bill.Id);
        builder.Property(bill => bill.Title).HasMaxLength(200).IsRequired();
        builder.Property(bill => bill.Description).HasMaxLength(1000);
        builder.Property(bill => bill.TotalAmount).HasPrecision(18, 2);
        builder.Property(bill => bill.Currency).HasMaxLength(3).IsRequired();
        builder.Property(bill => bill.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(bill => bill.SplitMethod).HasConversion<string>().HasMaxLength(20);
        builder.Property(bill => bill.CancellationReason).HasMaxLength(500);
        builder.Property(bill => bill.PaymentBankBin).HasMaxLength(6);
        builder.Property(bill => bill.PaymentBankName).HasMaxLength(150);
        builder.Property(bill => bill.PaymentAccountNumber).HasMaxLength(19);
        builder.Property(bill => bill.PaymentAccountName).HasMaxLength(100);
        builder.HasIndex(bill => bill.ReceivingPaymentAccountId);
        builder.Ignore(bill => bill.HasVietQrPaymentDestination);
        builder.Ignore(bill => bill.PaidAmount);
        builder.Ignore(bill => bill.OutstandingAmount);
        builder.Ignore(bill => bill.IsFullyPaid);

        builder
            .HasOne(bill => bill.CreatedByMember)
            .WithMany(member => member.CreatedBills)
            .HasForeignKey(bill => bill.CreatedByMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(bill => bill.ExpenseGroup)
            .WithMany(group => group.Bills)
            .HasForeignKey(bill => bill.ExpenseGroupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
