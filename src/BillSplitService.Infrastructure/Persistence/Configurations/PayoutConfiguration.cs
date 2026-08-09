using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class PayoutConfiguration : IEntityTypeConfiguration<Payout>
{
    public void Configure(EntityTypeBuilder<Payout> builder)
    {
        builder.ToTable("Payouts");
        builder.HasKey(payout => payout.Id);
        builder.Property(payout => payout.Provider).HasMaxLength(30).IsRequired();
        builder.Property(payout => payout.IdempotencyKey).HasMaxLength(150).IsRequired();
        builder.Property(payout => payout.GrossAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(payout => payout.ProviderFee).HasPrecision(18, 2).IsRequired();
        builder.Property(payout => payout.PlatformFee).HasPrecision(18, 2).IsRequired();
        builder.Property(payout => payout.NetAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(payout => payout.BankBin).HasMaxLength(6).IsRequired();
        builder.Property(payout => payout.BankCode).HasMaxLength(30).IsRequired();
        builder.Property(payout => payout.AccountNumber).HasMaxLength(50).IsRequired();
        builder.Property(payout => payout.AccountHolderName).HasMaxLength(150).IsRequired();
        builder.Property(payout => payout.ProviderPayoutId).HasMaxLength(100);
        builder.Property(payout => payout.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(payout => payout.FailureCode).HasMaxLength(100);

        builder.HasIndex(payout => payout.PaymentOrderId).IsUnique();
        builder.HasIndex(payout => payout.IdempotencyKey).IsUnique();
        builder.HasIndex(payout => payout.Status);
    }
}
