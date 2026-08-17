using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions");
        builder.HasKey(item => new { item.RoleId, item.PermissionId });
        builder.HasOne(item => item.Role)
            .WithMany(role => role.Permissions)
            .HasForeignKey(item => item.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Permission)
            .WithMany()
            .HasForeignKey(item => item.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
