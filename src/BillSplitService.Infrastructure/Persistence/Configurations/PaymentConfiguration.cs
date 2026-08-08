using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Amount).HasPrecision(18, 2);
        builder.Property(payment => payment.Note).HasMaxLength(500);
        builder.Property(payment => payment.Method).HasMaxLength(50).IsRequired();

        builder
            .HasOne(payment => payment.BillSplit)
            .WithMany(split => split.Payments)
            .HasForeignKey(payment => payment.BillSplitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(payment => payment.PaidByMember)
            .WithMany(member => member.Payments)
            .HasForeignKey(payment => payment.PaidByMemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
