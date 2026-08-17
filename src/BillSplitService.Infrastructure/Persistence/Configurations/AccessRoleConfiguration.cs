using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class AccessRoleConfiguration : IEntityTypeConfiguration<AccessRole>
{
    public void Configure(EntityTypeBuilder<AccessRole> builder)
    {
        builder.ToTable("AccessRoles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Code).HasMaxLength(100).IsRequired();
        builder.Property(role => role.Name).HasMaxLength(150).IsRequired();
        builder.Property(role => role.Description).HasMaxLength(500).IsRequired();
        builder.HasIndex(role => role.Code).IsUnique();
    }
}
