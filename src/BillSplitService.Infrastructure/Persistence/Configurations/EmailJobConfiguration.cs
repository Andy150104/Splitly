using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class EmailJobConfiguration : IEntityTypeConfiguration<EmailJob>
{
    public void Configure(EntityTypeBuilder<EmailJob> builder)
    {
        builder.ToTable("EmailJobs");
        builder.HasKey(job => job.Id);
        builder.Property(job => job.Recipient).HasMaxLength(320).IsRequired();
        builder.Property(job => job.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(job => job.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(job => job.RelatedEntityType).HasMaxLength(100).IsRequired();
        builder.Property(job => job.FailureReason).HasMaxLength(1000);
        builder.HasIndex(job => new { job.Status, job.NextAttemptAtUtc, job.CreatedAtUtc });
    }
}
