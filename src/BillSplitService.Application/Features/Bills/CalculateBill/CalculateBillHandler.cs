using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.CalculateBill;

public sealed class CalculateBillHandler(
    IBillRepository billRepository,
    IBillSplitCalculator calculator,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        BillSplitMethod method,
        IReadOnlyCollection<CustomAllocation> customAllocations,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can calculate splits.");
        }

        if (bill.Splits.Count == 0)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "BillMembersRequired", "At least one bill member is required.");
        }

        IReadOnlyCollection<(Guid MemberId, decimal Amount)> allocations;
        if (method == BillSplitMethod.Equal)
        {
            allocations = calculator
                .SplitEqually(bill.TotalAmount, bill.Splits.Select(split => split.MemberId).Order().ToArray(), bill.Currency)
                .Select(item => (item.MemberId, item.Amount))
                .ToArray();
        }
        else
        {
            allocations = customAllocations.Select(item => (item.MemberId, item.Amount)).ToArray();
            if (allocations.Select(item => item.MemberId).ToHashSet().SetEquals(bill.Splits.Select(split => split.MemberId)) is false)
            {
                return Result<Response>.Failure(ResultErrorType.Validation, "IncompleteAllocations", "Every bill member requires one allocation.");
            }
        }

        try
        {
            bill.SetSplits(allocations, method);
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidAllocations", exception.Message);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillSplitCalculated", nameof(Bill), bill.Id, clock.UtcNow, newValue: method.ToString()), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var items = bill.Splits.Select(split => new Allocation(split.MemberId, split.EmailSnapshot, split.Amount)).ToArray();
        return Result<Response>.Success(new Response(method.ToString(), items, items.Sum(item => item.Amount), bill.TotalAmount - items.Sum(item => item.Amount)));
    }

    public sealed record CustomAllocation(Guid MemberId, decimal Amount);
    public sealed record Allocation(Guid MemberId, string Email, decimal Amount);
    public sealed record Response(string Method, IReadOnlyCollection<Allocation> Allocations, decimal AllocatedTotal, decimal Difference);
}
