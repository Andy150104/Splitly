using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class MemberPermissionOverrideConfiguration : IEntityTypeConfiguration<MemberPermissionOverride>
{
    public void Configure(EntityTypeBuilder<MemberPermissionOverride> builder)
    {
        builder.ToTable("MemberPermissionOverrides");
        builder.HasKey(item => new { item.MemberId, item.PermissionId });
        builder.Property(item => item.Effect).HasConversion<string>().HasMaxLength(10);
        builder.HasOne(item => item.Member)
            .WithMany(member => member.PermissionOverrides)
            .HasForeignKey(item => item.MemberId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Permission)
            .WithMany()
            .HasForeignKey(item => item.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
