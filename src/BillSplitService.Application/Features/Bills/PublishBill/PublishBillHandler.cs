using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.PublishBill;

public sealed class PublishBillHandler(
    IBillRepository billRepository,
    IMemberPaymentAccountRepository paymentAccountRepository,
    IPayoutAccountRepository payoutAccountRepository,
    IPaymentCodeGenerator paymentCodeGenerator,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        Request? request = null,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can publish it.");
        }

        BeneficiaryPayoutAccount? payoutAccount = null;
        if (request?.PayoutAccountId is not null && request.PayoutAccountId != Guid.Empty)
        {
            payoutAccount = await payoutAccountRepository.GetOwnedByIdAsync(actorMemberId, request.PayoutAccountId.Value, cancellationToken: cancellationToken);
        }

        payoutAccount ??= await payoutAccountRepository.GetDefaultAsync(actorMemberId, cancellationToken);

        if (payoutAccount is not null)
        {
            bill.ConfigureConnectedPaymentDestination(
                payoutAccount.Id,
                payoutAccount.BankBin,
                payoutAccount.BankName,
                payoutAccount.AccountNumber,
                payoutAccount.AccountHolderName);
        }
        else
        {
            MemberPaymentAccount? connectedAccount =
                await paymentAccountRepository.GetDefaultConnectedAsync(actorMemberId, cancellationToken);
            if (connectedAccount is not null)
            {
                bill.ConfigureConnectedPaymentDestination(
                    connectedAccount.Id,
                    connectedAccount.BankBin,
                    connectedAccount.BankName,
                    connectedAccount.AccountNumber,
                    connectedAccount.AccountName);
            }
            else if (!bill.HasVietQrPaymentDestination)
            {
                return Result<Response>.Failure(
                    ResultErrorType.Conflict,
                    "PaymentAccountRequired",
                    "Please configure a beneficiary payout account or VietQR receiving account before publishing this bill.");
            }
        }

        foreach (BillSplit split in bill.Splits)
        {
            if (string.IsNullOrWhiteSpace(split.PaymentCode))
            {
                split.AssignPaymentCode(
                    await GenerateUniquePaymentCodeAsync(bill, cancellationToken));
            }
        }

        DateTimeOffset now = clock.UtcNow;
        try
        {
            bill.Publish(now);
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "BillCannotBePublished", exception.Message);
        }

        foreach (BillSplit split in bill.Splits)
        {
            await emailJobRepository.AddAsync(
                new EmailJob(split.EmailSnapshot, EmailJobType.PaymentRequest, nameof(BillSplit), split.Id, now),
                cancellationToken);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillPublished", nameof(Bill), bill.Id, now), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(bill.Id, bill.Status.ToString(), bill.PublishedAtUtc, bill.Splits.Count));
    }

    private async Task<string> GenerateUniquePaymentCodeAsync(
        Bill bill,
        CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            string candidate = paymentCodeGenerator.Generate();
            bool usedByCurrentBill = bill.Splits.Any(split =>
                string.Equals(split.PaymentCode, candidate, StringComparison.OrdinalIgnoreCase));
            if (!usedByCurrentBill &&
                !await billRepository.PaymentCodeExistsAsync(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("A unique payment code could not be generated.");
    }

    public sealed record Request(Guid? PayoutAccountId);

    public sealed record Response(Guid BillId, string Status, DateTimeOffset? PublishedAtUtc, int EmailJobCount);
}
