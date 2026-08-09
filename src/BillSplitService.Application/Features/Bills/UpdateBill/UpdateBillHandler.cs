using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.UpdateBill;

public sealed class UpdateBillHandler(
    IBillRepository billRepository,
    IExpenseGroupRepository groupRepository,
    IBillSplitCalculator splitCalculator,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        string title,
        decimal totalAmount,
        string currency,
        Guid? groupId,
        DateOnly? billDate,
        DateOnly? dueDate,
        string? description,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<bool>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can update it.");
        }

        if (groupId.HasValue && groupId != bill.ExpenseGroupId)
        {
            ExpenseGroup? group = await groupRepository.GetDetailsAsync(groupId.Value, cancellationToken);
            if (group is null || group.OwnerMemberId != actorMemberId || group.Status != ExpenseGroupStatus.Active)
            {
                return Result<bool>.Failure(
                    ResultErrorType.Forbidden,
                    "GroupUnavailable",
                    "The group cannot be used for this bill.");
            }
        }

        try
        {
            bill.UpdateDraft(title, totalAmount, currency, groupId, billDate, dueDate, description);
            if (bill.SplitMethod == Domain.Enums.BillSplitMethod.Equal && bill.Splits.Count > 0)
            {
                var allocations = splitCalculator
                    .SplitEqually(bill.TotalAmount, bill.Splits.Select(split => split.MemberId).Order().ToArray(), bill.Currency)
                    .Select(item => (item.MemberId, item.Amount));
                bill.SetSplits(allocations, Domain.Enums.BillSplitMethod.Equal);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Result<bool>.Failure(ResultErrorType.Conflict, "BillCannotBeUpdated", exception.Message);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillUpdated", nameof(Bill), bill.Id, clock.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
