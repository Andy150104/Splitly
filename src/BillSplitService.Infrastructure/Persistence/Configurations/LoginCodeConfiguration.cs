using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class LoginCodeConfiguration : IEntityTypeConfiguration<LoginCode>
{
    public void Configure(EntityTypeBuilder<LoginCode> builder)
    {
        builder.ToTable("LoginCodes");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(item => item.CodeHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(item => new { item.Email, item.IsUsed, item.ExpiresAtUtc });
    }
}
