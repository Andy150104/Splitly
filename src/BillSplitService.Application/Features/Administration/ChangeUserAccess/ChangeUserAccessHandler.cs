using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Administration.ChangeUserAccess;

public sealed class ChangeUserAccessHandler(
    IAccessControlRepository accessControlRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid targetMemberId,
        bool blocked,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        if (actorMemberId == targetMemberId)
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "AdministratorSelfLockout",
                "You cannot change your own role or blocked status.");
        }

        AccessRole? role = await accessControlRepository.GetRoleAsync(roleId, cancellationToken);
        if (role is null)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidRole", "Role was not found or is inactive.");
        }

        Member? member = await accessControlRepository.GetMemberAccessAsync(targetMemberId, forUpdate: true, cancellationToken);
        if (member is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Member was not found.");
        }

        string oldValue = $"{member.Status}/{member.Role.Code}";
        if (blocked && member.Status != MemberStatus.Blocked)
        {
            member.Block();
        }
        else if (!blocked && member.Status == MemberStatus.Blocked)
        {
            member.Unblock();
        }

        if (member.RoleId != role.Id)
        {
            member.AssignRole(role.Id);
        }

        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "MemberAccessChanged", nameof(Member), member.Id, clock.UtcNow, oldValue, $"{member.Status}/{role.Code}"),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(member.Id, member.Status.ToString(), role.Id, role.Code));
    }

    public sealed record Response(Guid MemberId, string Status, Guid RoleId, string RoleCode);
}
