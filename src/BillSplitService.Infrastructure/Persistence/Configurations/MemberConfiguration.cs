using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");
        builder.HasKey(member => member.Id);
        builder.Property(member => member.FullName).HasMaxLength(150).IsRequired();
        builder.Property(member => member.Email).HasMaxLength(320).IsRequired();
        builder.Property(member => member.GoogleSubject).HasMaxLength(255);
        builder.Property(member => member.AvatarUrl).HasMaxLength(2048);
        builder.Property(member => member.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(member => member.Role)
            .WithMany()
            .HasForeignKey(member => member.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(member => member.IsActive);
        builder.HasIndex(member => member.Email).IsUnique();
        builder.HasIndex(member => member.GoogleSubject).IsUnique().HasFilter("\"GoogleSubject\" IS NOT NULL");
        builder.HasIndex(member => member.RoleId);
    }
}
