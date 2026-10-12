using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class ConfigConfiguration : IEntityTypeConfiguration<Config>
{
    public void Configure(EntityTypeBuilder<Config> builder)
    {
        builder.ToTable("Configs");
        builder.HasKey(config => config.Id);
        builder.Property(config => config.Key).HasMaxLength(150).IsRequired();
        builder.Property(config => config.Value).HasMaxLength(4000).IsRequired();
        builder.HasIndex(config => config.Key).IsUnique();
    }
}
