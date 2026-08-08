using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Groups.RemoveGroupMember;

public sealed class RemoveGroupMemberHandler(
    IExpenseGroupRepository groupRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid actorMemberId, Guid groupId, Guid memberId, CancellationToken cancellationToken = default)
    {
        var group = await groupRepository.GetWithMembersByIdAsync(groupId, cancellationToken);
        if (group is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "GroupNotFound", "Group was not found.");
        }

        if (group.OwnerMemberId != actorMemberId)
        {
            return Result<bool>.Failure(ResultErrorType.Forbidden, "GroupOwnerRequired", "Only the group owner can remove members.");
        }

        try
        {
            group.RemoveMember(memberId);
        }
        catch (InvalidOperationException exception)
        {
            return Result<bool>.Failure(ResultErrorType.Conflict, "GroupMemberCannotBeRemoved", exception.Message);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "GroupMemberRemoved", nameof(ExpenseGroup), group.Id, clock.UtcNow, oldValue: memberId.ToString()), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
