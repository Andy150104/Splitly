namespace BillSplitService.Application.Events;

public sealed record PaymentCollectedEvent(
    Guid PaymentOrderId,
    Guid BeneficiaryMemberId,
    decimal Amount,
    string BankBin,
    string BankCode,
    string AccountNumber,
    string AccountHolderName,
    DateTimeOffset CollectedAtUtc);
