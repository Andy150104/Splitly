using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Payments.RecordManualPayment;

public sealed class RecordManualPaymentHandler(
    IBillRepository billRepository,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        Guid memberId,
        decimal amount,
        string method,
        DateTimeOffset? paidAtUtc,
        string? note,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can confirm manual payments.");
        }

        if (bill.Status is BillStatus.Draft or BillStatus.Cancelled or BillStatus.Paid)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "BillDoesNotAcceptPayment", "The bill does not accept payments.");
        }

        BillSplit? split = bill.Splits.SingleOrDefault(item => item.MemberId == memberId);
        if (split is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillMemberNotFound", "Bill member was not found.");
        }

        Payment payment;
        DateTimeOffset now = clock.UtcNow;
        try
        {
            payment = split.RecordPayment(amount, memberId, note, method, paidAtUtc ?? now, actorMemberId);
            bill.RefreshPaymentStatus(now);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidPaymentAmount", exception.Message);
        }

        await emailJobRepository.AddAsync(new EmailJob(split.EmailSnapshot, EmailJobType.PaymentConfirmation, nameof(Payment), payment.Id, now), cancellationToken);
        await auditRepository.AddAsync(new AuditLog(actorMemberId, "ManualPaymentRecorded", nameof(Payment), payment.Id, now, newValue: $"{amount} {bill.Currency}"), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(payment.Id, split.PaidAmount, split.RemainingAmount, split.Status.ToString(), bill.Status.ToString()));
    }

    public sealed record Response(Guid PaymentId, decimal PaidAmount, decimal RemainingAmount, string MemberStatus, string BillStatus);
}
