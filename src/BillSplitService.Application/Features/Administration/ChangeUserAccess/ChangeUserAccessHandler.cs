using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Administration.ChangeUserAccess;

public sealed class ChangeUserAccessHandler(
    IMemberRepository memberRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid targetMemberId,
        bool blocked,
        MemberRole role,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(role))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidMemberRole",
                "Member role must be User or Administrator.");
        }

        if (actorMemberId == targetMemberId && (blocked || role != MemberRole.Administrator))
        {
            return Result<Response>.Failure(
                ResultErrorType.Conflict,
                "AdministratorSelfLockout",
                "An administrator cannot block or demote the current account.");
        }

        Member? member = await memberRepository.GetByIdForUpdateAsync(targetMemberId, cancellationToken);
        if (member is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Member was not found.");
        }

        string oldValue = $"{member.Status}/{member.Role}";
        if (blocked && member.Status != MemberStatus.Blocked)
        {
            member.Block();
        }
        else if (!blocked && member.Status == MemberStatus.Blocked)
        {
            member.Unblock();
        }

        if (role == MemberRole.Administrator)
        {
            member.PromoteToAdministrator();
        }
        else
        {
            member.DemoteToUser();
        }

        await auditRepository.AddAsync(
            new AuditLog(
                actorMemberId,
                "MemberAccessChanged",
                nameof(Member),
                member.Id,
                clock.UtcNow,
                oldValue,
                $"{member.Status}/{member.Role}"),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            member.Id,
            member.Status.ToString(),
            member.Role.ToString()));
    }

    public sealed record Response(Guid MemberId, string Status, string Role);
}
