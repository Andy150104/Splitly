using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.SendBillReminders;

public sealed class SendBillRemindersHandler(
    IBillRepository billRepository,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        IReadOnlyCollection<Guid> memberIds,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can send reminders.");
        }

        if (bill.Status is BillStatus.Draft or BillStatus.Cancelled or BillStatus.Paid)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "BillCannotBeReminded", "The bill does not accept reminders.");
        }

        DateTimeOffset now = clock.UtcNow;
        var targets = bill.Splits
            .Where(split => split.RemainingAmount > 0 && (memberIds.Count == 0 || memberIds.Contains(split.MemberId)))
            .ToArray();
        foreach (var split in targets)
        {
            split.MarkReminderSent(now);
            await emailJobRepository.AddAsync(new EmailJob(split.EmailSnapshot, EmailJobType.PaymentReminder, nameof(BillSplit), split.Id, now), cancellationToken);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillRemindersRequested", nameof(Bill), bill.Id, now, newValue: string.Join(',', targets.Select(split => split.MemberId))), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(targets.Length));
    }

    public sealed record Response(int QueuedCount);
}
