using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.CancelBill;

public sealed class CancelBillHandler(
    IBillRepository billRepository,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid actorMemberId, Guid billId, string reason, CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<bool>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can cancel it.");
        }

        DateTimeOffset now = clock.UtcNow;
        try
        {
            bill.Cancel(reason, now);
        }
        catch (InvalidOperationException exception)
        {
            return Result<bool>.Failure(ResultErrorType.Conflict, "BillCannotBeCancelled", exception.Message);
        }

        foreach (var split in bill.Splits)
        {
            await emailJobRepository.AddAsync(new EmailJob(split.EmailSnapshot, EmailJobType.BillCancelled, nameof(Bill), bill.Id, now), cancellationToken);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillCancelled", nameof(Bill), bill.Id, now, newValue: reason), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
