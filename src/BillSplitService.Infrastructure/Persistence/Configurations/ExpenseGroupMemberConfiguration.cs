using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseGroupMemberConfiguration : IEntityTypeConfiguration<ExpenseGroupMember>
{
    public void Configure(EntityTypeBuilder<ExpenseGroupMember> builder)
    {
        builder.ToTable("ExpenseGroupMembers");
        builder.HasKey(membership => new { membership.ExpenseGroupId, membership.MemberId });
        builder.Property(membership => membership.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(membership => membership.Status).HasConversion<string>().HasMaxLength(20);

        builder
            .HasOne(membership => membership.ExpenseGroup)
            .WithMany(group => group.Members)
            .HasForeignKey(membership => membership.ExpenseGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(membership => membership.Member)
            .WithMany(member => member.GroupMemberships)
            .HasForeignKey(membership => membership.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
