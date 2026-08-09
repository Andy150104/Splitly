using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class MemberPaymentAccount : AuditableEntity, IAggregateRoot
{
    private MemberPaymentAccount()
    {
    }

    public MemberPaymentAccount(
        Guid memberId,
        string bankBin,
        string bankCode,
        string bankName,
        string accountNumber,
        string accountName,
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
        AccountName = NormalizeRequired(accountName, nameof(accountName));
        IsDefault = isDefault;
        Status = PaymentAccountStatus.Connected;
    }

    public Guid MemberId { get; private set; }
    public string BankBin { get; private set; } = string.Empty;
    public string BankCode { get; private set; } = string.Empty;
    public string BankName { get; private set; } = string.Empty;
    public string AccountNumber { get; private set; } = string.Empty;
    public string AccountName { get; private set; } = string.Empty;
    public PaymentAccountStatus Status { get; private set; } = PaymentAccountStatus.Connected;
    public bool IsDefault { get; private set; }

    public bool IsConnected => Status == PaymentAccountStatus.Connected;

    public void MakeDefault()
    {
        if (!IsConnected)
        {
            throw new InvalidOperationException("Only a connected payment account can be the default.");
        }

        IsDefault = true;
    }

    public void RemoveDefault() => IsDefault = false;

    public void Disconnect()
    {
        Status = PaymentAccountStatus.Disconnected;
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
