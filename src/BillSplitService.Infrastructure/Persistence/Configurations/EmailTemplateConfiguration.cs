using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.ToTable("EmailTemplates");
        builder.HasKey(template => template.Id);
        builder.Property(template => template.Type).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(template => template.SubjectTemplate).HasMaxLength(300).IsRequired();
        builder.Property(template => template.BodyTemplate).IsRequired();
        builder.Property(template => template.IsHtml).IsRequired();
        builder.HasIndex(template => template.Type).IsUnique();
    }
}
