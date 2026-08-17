using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Features.Admin.GetMemberPermissions;
using BillSplitService.Application.Models;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Admin.UpdateMemberRole;

public sealed class UpdateMemberRoleHandler(
    IAccessControlRepository accessControlRepository,
    IRepository<AuditLog> auditRepository,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<MemberPermissionsDto>> HandleAsync(
        Guid actorMemberId,
        Guid memberId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        if (actorMemberId == memberId)
        {
            return Result<MemberPermissionsDto>.Failure(
                ResultErrorType.Conflict,
                "SelfRoleChangeNotAllowed",
                "You cannot change your own role.");
        }

        AccessRole? role = await accessControlRepository.GetRoleAsync(roleId, cancellationToken);
        if (role is null)
        {
            return Result<MemberPermissionsDto>.Failure(ResultErrorType.Validation, "InvalidRole", "Role was not found or is inactive.");
        }

        Member? member = await accessControlRepository.GetMemberAccessAsync(memberId, forUpdate: true, cancellationToken);
        if (member is null)
        {
            return Result<MemberPermissionsDto>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Member was not found.");
        }

        string oldRole = member.Role.Code;
        member.AssignRole(role.Id);
        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "MemberRoleChanged", nameof(Member), member.Id, clock.UtcNow, oldRole, role.Code),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        member = await accessControlRepository.GetMemberAccessAsync(memberId, cancellationToken: cancellationToken);
        return Result<MemberPermissionsDto>.Success(MemberPermissionsMapper.Map(member!));
    }
}
