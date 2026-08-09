using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Bills.ConfigureVietQrPayment;

public sealed class ConfigureVietQrPaymentHandler(
    IBillRepository billRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        string bankBin,
        string bankName,
        string accountNumber,
        string accountName,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can configure the payment destination.");
        }

        if (!string.Equals(bill.Currency, "VND", StringComparison.OrdinalIgnoreCase))
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "VietQrRequiresVnd", "VietQR payment requests currently require a VND bill.");
        }

        try
        {
            bill.ConfigureVietQrPaymentDestination(bankBin, bankName, accountNumber, accountName);
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "BillMustBeDraft", exception.Message);
        }
        catch (ArgumentException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidVietQrPaymentDestination", exception.Message);
        }

        DateTimeOffset now = clock.UtcNow;
        string configuredAccountNumber = bill.PaymentAccountNumber!;
        string maskedAccountNumber = configuredAccountNumber.Length <= 4
            ? "****"
            : $"****{configuredAccountNumber[^4..]}";
        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "VietQrPaymentDestinationConfigured", nameof(Bill), bill.Id, now,
                newValue: $"{bill.PaymentBankBin}:{maskedAccountNumber}"),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            bill.Id,
            bill.PaymentBankBin!,
            bill.PaymentBankName!,
            bill.PaymentAccountNumber!,
            bill.PaymentAccountName!));
    }

    public sealed record Response(
        Guid BillId,
        string BankBin,
        string BankName,
        string AccountNumber,
        string AccountName);
}
