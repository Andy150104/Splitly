using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class BillSplitConfiguration : IEntityTypeConfiguration<BillSplit>
{
    public void Configure(EntityTypeBuilder<BillSplit> builder)
    {
        builder.ToTable("BillSplits");
        builder.HasKey(split => split.Id);
        builder.Property(split => split.Amount).HasPrecision(18, 2);
        builder.Property(split => split.PaidAmount).HasPrecision(18, 2);
        builder.Property(split => split.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(split => split.EmailSnapshot).HasMaxLength(320).IsRequired();
        builder.Property(split => split.PaymentCode).HasMaxLength(32);
        builder.Ignore(split => split.RemainingAmount);
        builder.HasIndex(split => new { split.BillId, split.MemberId }).IsUnique();
        builder.HasIndex(split => split.PaymentCode).IsUnique();

        builder
            .HasOne(split => split.Bill)
            .WithMany(bill => bill.Splits)
            .HasForeignKey(split => split.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(split => split.Member)
            .WithMany(member => member.BillSplits)
            .HasForeignKey(split => split.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
