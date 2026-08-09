using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class BeneficiaryPayoutAccount : AuditableEntity, IAggregateRoot
{
    private BeneficiaryPayoutAccount()
    {
    }

    public BeneficiaryPayoutAccount(
        Guid memberId,
        string bankBin,
        string bankCode,
        string bankName,
        string accountNumber,
        string accountHolderName,
        bool isDefault)
    {
        if (memberId == Guid.Empty)
        {
            throw new ArgumentException("Member ID is required.", nameof(memberId));
        }

        MemberId = memberId;
        BankBin = NormalizeBankBin(bankBin);
        BankCode = NormalizeRequired(bankCode, nameof(bankCode));
        BankName = NormalizeRequired(bankName, nameof(bankName));
        AccountNumber = NormalizeAccountNumber(accountNumber);
        AccountHolderName = NormalizeRequired(accountHolderName, nameof(accountHolderName));
        IsDefault = isDefault;
        Status = PayoutAccountStatus.Verified;
    }

    public Guid MemberId { get; private set; }
    public string BankBin { get; private set; } = string.Empty;
    public string BankCode { get; private set; } = string.Empty;
    public string BankName { get; private set; } = string.Empty;
    public string AccountNumber { get; private set; } = string.Empty;
    public string AccountHolderName { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public PayoutAccountStatus Status { get; private set; } = PayoutAccountStatus.Verified;

    public bool IsActive => Status == PayoutAccountStatus.Verified;

    public void MakeDefault()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("Only an active payout account can be set as default.");
        }

        IsDefault = true;
    }

    public void RemoveDefault() => IsDefault = false;

    public void Disable()
    {
        Status = PayoutAccountStatus.Disabled;
        IsDefault = false;
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        return value.Trim();
    }

    private static string NormalizeBankBin(string bankBin)
    {
        string normalized = NormalizeRequired(bankBin, nameof(bankBin));
        if (normalized.Length != 6 || normalized.Any(character => !char.IsDigit(character)))
        {
            throw new ArgumentException("Bank BIN must contain exactly 6 digits.", nameof(bankBin));
        }

        return normalized;
    }

    private static string NormalizeAccountNumber(string accountNumber)
    {
        string normalized = NormalizeRequired(accountNumber, nameof(accountNumber)).Replace(" ", string.Empty);
        if (normalized.Length is < 3 or > 50)
        {
            throw new ArgumentException("Account number must contain 3 to 50 characters.", nameof(accountNumber));
        }

        return normalized;
    }
}
