using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseGroupConfiguration : IEntityTypeConfiguration<ExpenseGroup>
{
    public void Configure(EntityTypeBuilder<ExpenseGroup> builder)
    {
        builder.ToTable("ExpenseGroups");
        builder.HasKey(group => group.Id);
        builder.Property(group => group.Name).HasMaxLength(150).IsRequired();
        builder.Property(group => group.Description).HasMaxLength(500);
        builder.Property(group => group.Status).HasConversion<string>().HasMaxLength(20);

        builder
            .HasOne<Member>()
            .WithMany()
            .HasForeignKey(group => group.OwnerMemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
