using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class PaymentOrderConfiguration : IEntityTypeConfiguration<PaymentOrder>
{
    public void Configure(EntityTypeBuilder<PaymentOrder> builder)
    {
        builder.ToTable("PaymentOrders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(order => order.Currency).HasMaxLength(3).IsRequired();
        builder.Property(order => order.Provider).HasMaxLength(30).IsRequired();
        builder.Property(order => order.ProviderOrderId).HasMaxLength(100).IsRequired();
        builder.Property(order => order.BeneficiaryBankBin).HasMaxLength(6).IsRequired();
        builder.Property(order => order.BeneficiaryBankCode).HasMaxLength(30).IsRequired();
        builder.Property(order => order.BeneficiaryAccountNumber).HasMaxLength(50).IsRequired();
        builder.Property(order => order.BeneficiaryAccountHolderName).HasMaxLength(150).IsRequired();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasIndex(order => new { order.Provider, order.ProviderOrderId }).IsUnique();
        builder.HasIndex(order => order.BillSplitId);
    }
}
