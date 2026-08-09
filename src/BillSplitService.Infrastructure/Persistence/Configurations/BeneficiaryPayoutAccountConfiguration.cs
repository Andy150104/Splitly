using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class BeneficiaryPayoutAccountConfiguration : IEntityTypeConfiguration<BeneficiaryPayoutAccount>
{
    public void Configure(EntityTypeBuilder<BeneficiaryPayoutAccount> builder)
    {
        builder.ToTable("BeneficiaryPayoutAccounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.BankBin).HasMaxLength(6).IsRequired();
        builder.Property(account => account.BankCode).HasMaxLength(30).IsRequired();
        builder.Property(account => account.BankName).HasMaxLength(150).IsRequired();
        builder.Property(account => account.AccountNumber).HasMaxLength(50).IsRequired();
        builder.Property(account => account.AccountHolderName).HasMaxLength(150).IsRequired();
        builder.Property(account => account.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasIndex(account => account.MemberId);
        builder.HasIndex(account => new { account.MemberId, account.IsDefault });
    }
}
