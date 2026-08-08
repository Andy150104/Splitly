using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.AccessTokenHash).HasMaxLength(64).IsRequired();
        builder.Property(session => session.RefreshTokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(session => session.AccessTokenHash).IsUnique();
        builder.HasIndex(session => session.RefreshTokenHash).IsUnique();
        builder
            .HasOne<Member>()
            .WithMany()
            .HasForeignKey(session => session.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
