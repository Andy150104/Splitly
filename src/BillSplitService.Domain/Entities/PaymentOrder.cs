using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class PaymentOrder : AuditableEntity, IAggregateRoot
{
    private PaymentOrder()
    {
    }

    public PaymentOrder(
        Guid billId,
        Guid billSplitId,
        Guid beneficiaryMemberId,
        decimal amount,
        string currency,
        string provider,
        string providerOrderId,
        string? paymentUrl,
        string? qrPayload,
        string? qrImageUrl,
        string beneficiaryBankBin,
        string beneficiaryBankCode,
        string beneficiaryAccountNumber,
        string beneficiaryAccountHolderName)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        BillId = billId;
        BillSplitId = billSplitId;
        BeneficiaryMemberId = beneficiaryMemberId;
        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
        Provider = provider.Trim();
        ProviderOrderId = providerOrderId.Trim();
        PaymentUrl = paymentUrl?.Trim();
        QrPayload = qrPayload?.Trim();
        QrImageUrl = qrImageUrl?.Trim();
        BeneficiaryBankBin = beneficiaryBankBin.Trim();
        BeneficiaryBankCode = beneficiaryBankCode.Trim();
        BeneficiaryAccountNumber = beneficiaryAccountNumber.Trim();
        BeneficiaryAccountHolderName = beneficiaryAccountHolderName.Trim();
        Status = PaymentOrderStatus.Pending;
    }

    public Guid BillId { get; private set; }
    public Guid BillSplitId { get; private set; }
    public Guid BeneficiaryMemberId { get; private set; }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "VND";

    public string Provider { get; private set; } = string.Empty;
    public string ProviderOrderId { get; private set; } = string.Empty;

    public string? PaymentUrl { get; private set; }
    public string? QrPayload { get; private set; }
    public string? QrImageUrl { get; private set; }

    public string BeneficiaryBankBin { get; private set; } = string.Empty;
    public string BeneficiaryBankCode { get; private set; } = string.Empty;
    public string BeneficiaryAccountNumber { get; private set; } = string.Empty;
    public string BeneficiaryAccountHolderName { get; private set; } = string.Empty;

    public PaymentOrderStatus Status { get; private set; } = PaymentOrderStatus.Pending;
    public DateTimeOffset? CollectedAtUtc { get; private set; }

    public void MarkCollected(DateTimeOffset collectedAtUtc)
    {
        if (Status == PaymentOrderStatus.Collected)
        {
            return;
        }

        if (Status != PaymentOrderStatus.Pending)
        {
            throw new InvalidOperationException($"A {Status} payment order cannot be marked as collected.");
        }

        Status = PaymentOrderStatus.Collected;
        CollectedAtUtc = collectedAtUtc;
    }

    public void Cancel()
    {
        if (Status == PaymentOrderStatus.Collected)
        {
            throw new InvalidOperationException("A collected payment order cannot be cancelled.");
        }

        Status = PaymentOrderStatus.Cancelled;
    }
}
