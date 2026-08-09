using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class WebhookInboxConfiguration : IEntityTypeConfiguration<WebhookInbox>
{
    public void Configure(EntityTypeBuilder<WebhookInbox> builder)
    {
        builder.ToTable("WebhookInbox");
        builder.HasKey(inbox => inbox.Id);
        builder.Property(inbox => inbox.Provider).HasMaxLength(30).IsRequired();
        builder.Property(inbox => inbox.EventId).HasMaxLength(150).IsRequired();

        builder.HasIndex(inbox => new { inbox.Provider, inbox.EventId }).IsUnique();
    }
}
