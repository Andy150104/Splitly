using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.CreateBill;

public sealed class CreateBillHandler(
    IBillRepository billRepository,
    IExpenseGroupRepository groupRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        string title,
        decimal totalAmount,
        string currency,
        Guid? groupId,
        DateOnly? billDate,
        DateOnly? dueDate,
        string? description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200 || totalAmount <= 0 || currency.Trim().Length != 3)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidBill", "Bill title, amount, or currency is invalid.");
        }

        if (dueDate.HasValue && billDate.HasValue && dueDate < billDate)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidDueDate", "Due date cannot be earlier than bill date.");
        }

        if (groupId.HasValue)
        {
            var group = await groupRepository.GetDetailsAsync(groupId.Value, cancellationToken);
            if (group is null || group.OwnerMemberId != actorMemberId || group.Status != ExpenseGroupStatus.Active)
            {
                return Result<Response>.Failure(ResultErrorType.Forbidden, "GroupUnavailable", "The group cannot be used to create this bill.");
            }
        }

        var bill = new Bill(title, totalAmount, currency, actorMemberId, groupId, dueDate, description, billDate);
        await billRepository.AddAsync(bill, cancellationToken);
        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillCreated", nameof(Bill), bill.Id, clock.UtcNow), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(bill.Id, bill.Status.ToString()));
    }

    public sealed record Response(Guid BillId, string Status);
}
