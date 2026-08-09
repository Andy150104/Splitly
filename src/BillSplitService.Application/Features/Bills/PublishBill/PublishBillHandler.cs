using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Application.Services;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.PublishBill;

public sealed class PublishBillHandler(
    IBillRepository billRepository,
    IPayoutAccountRepository payoutAccountRepository,
    IPaymentOrderRepository paymentOrderRepository,
    IPaymentCodeGenerator paymentCodeGenerator,
    PayOsPaymentOrderFactory paymentOrderFactory,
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
            payoutAccount = await payoutAccountRepository.GetOwnedByIdAsync(
                actorMemberId,
                request.PayoutAccountId.Value,
                cancellationToken: cancellationToken);

            if (payoutAccount is null || !payoutAccount.IsActive)
            {
                return Result<Response>.Failure(
                    ResultErrorType.Conflict,
                    "PayoutAccountInvalid",
                    "The selected beneficiary payout account does not exist or is not active.");
            }
        }

        payoutAccount ??= await payoutAccountRepository.GetDefaultAsync(actorMemberId, cancellationToken);
        if (payoutAccount is null)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "PayoutAccountRequired",
                "Configure an active beneficiary payout account before publishing. PayOS collection needs this snapshot for the automatic payout to the bill owner.");
        }

        bill.ConfigureConnectedPaymentDestination(
            payoutAccount.Id,
            payoutAccount.BankBin,
            payoutAccount.BankName,
            payoutAccount.AccountNumber,
            payoutAccount.AccountHolderName);

        DateTimeOffset now = clock.UtcNow;
        try
        {
            foreach (BillSplit split in bill.Splits)
            {
                if (string.IsNullOrWhiteSpace(split.PaymentCode))
                {
                    split.AssignPaymentCode(await GenerateUniquePaymentCodeAsync(bill, cancellationToken));
                }
            }

            // Validate the aggregate before calling the external provider. This only mutates
            // the tracked in-memory aggregate; the database is persisted once below.
            bill.Publish(now);

            // Auto-status requires every unpaid split to pay a PayOS PaymentOrder. A generic
            // VietQR that transfers directly to the owner's bank account has no PayOS webhook
            // and therefore cannot drive BillSplit.RecordPayment/RefreshPaymentStatus.
            foreach (BillSplit split in bill.Splits.Where(item => item.RemainingAmount > 0))
            {
                PaymentOrder paymentOrder = await paymentOrderFactory.CreateAsync(
                    bill,
                    split,
                    payoutAccount,
                    cancellationToken);

                await paymentOrderRepository.AddAsync(paymentOrder, cancellationToken);
                await emailJobRepository.AddAsync(
                    new EmailJob(split.EmailSnapshot, EmailJobType.PaymentRequest, nameof(BillSplit), split.Id, now),
                    cancellationToken);
            }

            await auditRepository.AddAsync(
                new AuditLog(actorMemberId, "BillPublished", nameof(Bill), bill.Id, now),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "BillPublishFailed",
                exception.Message);
        }

        return Result<Response>.Success(
            new Response(bill.Id, bill.Status.ToString(), bill.PublishedAtUtc, bill.Splits.Count));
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
