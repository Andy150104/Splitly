using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class SupportRequestConfiguration : IEntityTypeConfiguration<SupportRequest>
{
    public void Configure(EntityTypeBuilder<SupportRequest> builder)
    {
        builder.ToTable("SupportRequests");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.ContactEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(item => item.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(item => item.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(item => item.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(item => item.ResolutionNote)
            .HasMaxLength(2000);

        builder.HasOne(item => item.Member)
            .WithMany()
            .HasForeignKey(item => item.MemberId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(item => item.Bill)
            .WithMany()
            .HasForeignKey(item => item.BillId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(item => item.PaymentOrder)
            .WithMany()
            .HasForeignKey(item => item.PaymentOrderId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(item => item.ResolvedByMember)
            .WithMany()
            .HasForeignKey(item => item.ResolvedByMemberId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(item => item.Status);
        builder.HasIndex(item => item.Type);
    }
}
