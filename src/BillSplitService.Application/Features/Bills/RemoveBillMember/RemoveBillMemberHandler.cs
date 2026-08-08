using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Bills.RemoveBillMember;

public sealed class RemoveBillMemberHandler(
    IBillRepository billRepository,
    IBillSplitCalculator splitCalculator,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid actorMemberId, Guid billId, Guid memberId, CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<bool>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can remove members.");
        }

        try
        {
            bill.RemoveMember(memberId);
            if (bill.SplitMethod == Domain.Enums.BillSplitMethod.Equal && bill.Splits.Count > 0)
            {
                var allocations = splitCalculator
                    .SplitEqually(bill.TotalAmount, bill.Splits.Select(split => split.MemberId).Order().ToArray(), bill.Currency)
                    .Select(item => (item.MemberId, item.Amount));
                bill.SetSplits(allocations, Domain.Enums.BillSplitMethod.Equal);
            }
        }
        catch (InvalidOperationException exception)
        {
            return Result<bool>.Failure(ResultErrorType.Conflict, "BillMemberCannotBeRemoved", exception.Message);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillMemberRemoved", nameof(Bill), bill.Id, clock.UtcNow, oldValue: memberId.ToString()), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
