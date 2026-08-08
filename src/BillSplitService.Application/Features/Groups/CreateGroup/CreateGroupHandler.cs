using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Groups.CreateGroup;

public sealed class CreateGroupHandler(
    IExpenseGroupRepository groupRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150 || description?.Length > 500)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidGroup", "Group name or description is invalid.");
        }

        var group = new ExpenseGroup(name, actorMemberId, description);
        await groupRepository.AddAsync(group, cancellationToken);
        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "GroupCreated", nameof(ExpenseGroup), group.Id, clock.UtcNow),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(group.Id, group.Name, group.Status.ToString()));
    }

    public sealed record Response(Guid GroupId, string Name, string Status);
}
