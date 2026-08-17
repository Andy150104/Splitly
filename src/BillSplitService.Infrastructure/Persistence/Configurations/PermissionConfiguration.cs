using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(permission => permission.Id);
        builder.Property(permission => permission.Code).HasMaxLength(100).IsRequired();
        builder.Property(permission => permission.Name).HasMaxLength(150).IsRequired();
        builder.Property(permission => permission.Description).HasMaxLength(500).IsRequired();
        builder.Property(permission => permission.GroupCode).HasMaxLength(100).IsRequired();
        builder.Property(permission => permission.GroupName).HasMaxLength(150).IsRequired();
        builder.HasIndex(permission => permission.Code).IsUnique();
        builder.HasIndex(permission => new { permission.GroupCode, permission.SortOrder });
    }
}
