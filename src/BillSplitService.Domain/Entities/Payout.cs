using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class Payout : AuditableEntity, IAggregateRoot
{
    private Payout()
    {
    }

    public Payout(
        Guid paymentOrderId,
        Guid beneficiaryMemberId,
        string provider,
        string idempotencyKey,
        decimal grossAmount,
        decimal providerFee,
        decimal platformFee,
        string bankBin,
        string bankCode,
        string accountNumber,
        string accountHolderName)
    {
        if (grossAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(grossAmount), "Gross amount must be greater than zero.");
        }

        PaymentOrderId = paymentOrderId;
        BeneficiaryMemberId = beneficiaryMemberId;
        Provider = provider.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        GrossAmount = grossAmount;
        ProviderFee = providerFee;
        PlatformFee = platformFee;
        NetAmount = grossAmount - providerFee - platformFee;
        BankBin = bankBin.Trim();
        BankCode = bankCode.Trim();
        AccountNumber = accountNumber.Trim();
        AccountHolderName = accountHolderName.Trim();
        Status = PayoutStatus.AwaitingApproval;
    }

    public Guid PaymentOrderId { get; private set; }
    public Guid BeneficiaryMemberId { get; private set; }

    public string Provider { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;

    public decimal GrossAmount { get; private set; }
    public decimal ProviderFee { get; private set; }
    public decimal PlatformFee { get; private set; }
    public decimal NetAmount { get; private set; }

    public string BankBin { get; private set; } = string.Empty;
    public string BankCode { get; private set; } = string.Empty;
    public string AccountNumber { get; private set; } = string.Empty;
    public string AccountHolderName { get; private set; } = string.Empty;

    public string? ProviderPayoutId { get; private set; }
    public PayoutStatus Status { get; private set; } = PayoutStatus.Pending;
    public int AttemptCount { get; private set; }

    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? SettledAtUtc { get; private set; }

    public string? FailureCode { get; private set; }
    public string? FailureMessage { get; private set; }
    public string? ManualResolutionNote { get; private set; }

    public void Approve()
    {
        if (Status != PayoutStatus.AwaitingApproval)
        {
            throw new InvalidOperationException($"A payout in status {Status} cannot be approved.");
        }
        Status = PayoutStatus.Pending;
    }

    public void MarkProcessing(string? providerPayoutId, DateTimeOffset submittedAtUtc)
    {
        if (Status != PayoutStatus.Pending)
        {
            throw new InvalidOperationException("Only an approved payout can be submitted.");
        }
        Status = PayoutStatus.Processing;
        ProviderPayoutId = providerPayoutId?.Trim();
        SubmittedAtUtc = submittedAtUtc;
        AttemptCount++;
    }

    public void MarkSettled(DateTimeOffset settledAtUtc)
    {
        Status = PayoutStatus.Settled;
        SettledAtUtc = settledAtUtc;
    }

    public void MarkRequiresReview(string code, string message)
    {
        Status = PayoutStatus.RequiresReview;
        FailureCode = code.Trim();
        FailureMessage = message.Trim();
    }

    public void MarkFailed(string code, string message)
    {
        Status = PayoutStatus.Failed;
        FailureCode = code.Trim();
        FailureMessage = message.Trim();
    }

    public void ResolveManually(string note, DateTimeOffset resolvedAtUtc)
    {
        Status = PayoutStatus.Settled;
        ManualResolutionNote = note.Trim();
        SettledAtUtc = resolvedAtUtc;
    }

    public void UpdateDestination(string bankBin, string bankCode, string accountNumber, string accountHolderName)
    {
        BankBin = bankBin.Trim();
        BankCode = bankCode.Trim();
        AccountNumber = accountNumber.Trim();
        AccountHolderName = accountHolderName.Trim();
        Status = PayoutStatus.Pending;
        ProviderPayoutId = null;
        FailureCode = null;
        FailureMessage = null;
    }

    public void PrepareRetry(string idempotencyKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        if (Status is not PayoutStatus.RequiresReview and not PayoutStatus.Failed and not PayoutStatus.RetryPending and not PayoutStatus.Pending)
        {
            throw new InvalidOperationException($"A payout in status {Status} cannot be prepared for retry.");
        }

        IdempotencyKey = idempotencyKey.Trim();
        ProviderPayoutId = null;
        Status = PayoutStatus.Pending;
        FailureCode = null;
        FailureMessage = null;
    }
}
