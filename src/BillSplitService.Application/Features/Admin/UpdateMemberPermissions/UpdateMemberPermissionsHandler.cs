using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Features.Admin.GetMemberPermissions;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Application.Features.Admin.UpdateMemberPermissions;

public sealed class UpdateMemberPermissionsHandler(
    IAccessControlRepository accessControlRepository,
    IRepository<AuditLog> auditRepository,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<MemberPermissionsDto>> HandleAsync(
        Guid actorMemberId,
        Guid memberId,
        IEnumerable<string> effectivePermissionCodes,
        CancellationToken cancellationToken = default)
    {
        if (actorMemberId == memberId)
        {
            return Result<MemberPermissionsDto>.Failure(
                ResultErrorType.Conflict,
                "SelfPermissionChangeNotAllowed",
                "You cannot change your own permissions.");
        }

        Member? member = await accessControlRepository.GetMemberAccessAsync(memberId, forUpdate: true, cancellationToken);
        if (member is null)
        {
            return Result<MemberPermissionsDto>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Member was not found.");
        }

        var available = await accessControlRepository.ListPermissionsAsync(cancellationToken);
        var byCode = available.ToDictionary(permission => permission.Code, StringComparer.OrdinalIgnoreCase);
        var desired = effectivePermissionCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] invalidCodes = desired.Where(code => !byCode.ContainsKey(code)).Order().ToArray();
        if (invalidCodes.Length > 0)
        {
            return Result<MemberPermissionsDto>.Failure(
                ResultErrorType.Validation,
                "InvalidPermissionCodes",
                $"Unknown or inactive permission codes: {string.Join(", ", invalidCodes)}.");
        }

        var roleDefaults = member.Role.Permissions
            .Where(item => item.Permission.IsActive)
            .Select(item => item.Permission.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var overrides = desired.Except(roleDefaults, StringComparer.OrdinalIgnoreCase)
            .Select(code => new MemberPermissionOverride(member.Id, byCode[code].Id, PermissionOverrideEffect.Grant))
            .Concat(roleDefaults.Except(desired, StringComparer.OrdinalIgnoreCase)
                .Select(code => new MemberPermissionOverride(member.Id, byCode[code].Id, PermissionOverrideEffect.Deny)))
            .ToArray();

        string oldPermissions = string.Join(",", BillSplitService.Domain.Services.AccessControlEvaluator.Calculate(member).Order());
        member.ReplacePermissionOverrides(overrides);
        await auditRepository.AddAsync(
            new AuditLog(
                actorMemberId,
                "MemberPermissionsChanged",
                nameof(Member),
                member.Id,
                clock.UtcNow,
                oldPermissions,
                string.Join(",", desired.Order())),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        member = await accessControlRepository.GetMemberAccessAsync(memberId, cancellationToken: cancellationToken);
        return Result<MemberPermissionsDto>.Success(MemberPermissionsMapper.Map(member!));
    }
}
