using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.PublishBill;

public sealed class PublishBillHandler(
    IBillRepository billRepository,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(Guid actorMemberId, Guid billId, CancellationToken cancellationToken = default)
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
                new EmailJob(split.EmailSnapshot, EmailJobType.PaymentRequest, nameof(Bill), bill.Id, now),
                cancellationToken);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillPublished", nameof(Bill), bill.Id, now), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(bill.Id, bill.Status.ToString(), bill.PublishedAtUtc, bill.Splits.Count));
    }

    public sealed record Response(Guid BillId, string Status, DateTimeOffset? PublishedAtUtc, int EmailJobCount);
}
