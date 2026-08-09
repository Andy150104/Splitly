using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillSplitService.Infrastructure.Persistence.Configurations;

internal sealed class MemberPaymentAccountConfiguration : IEntityTypeConfiguration<MemberPaymentAccount>
{
    public void Configure(EntityTypeBuilder<MemberPaymentAccount> builder)
    {
        builder.ToTable("MemberPaymentAccounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.BankBin).HasMaxLength(6).IsRequired();
        builder.Property(account => account.BankCode).HasMaxLength(30).IsRequired();
        builder.Property(account => account.BankName).HasMaxLength(150).IsRequired();
        builder.Property(account => account.AccountNumber).HasMaxLength(50).IsRequired();
        builder.Property(account => account.AccountName).HasMaxLength(150).IsRequired();
        builder.Property(account => account.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Ignore(account => account.IsConnected);

        builder.HasIndex(account => new { account.MemberId, account.AccountNumber, account.BankBin }).IsUnique();
        builder.HasIndex(account => new { account.MemberId, account.IsDefault });

        builder
            .HasOne<Member>()
            .WithMany()
            .HasForeignKey(account => account.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
