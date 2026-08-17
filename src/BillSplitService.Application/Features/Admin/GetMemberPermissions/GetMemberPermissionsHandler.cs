using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using BillSplitService.Domain.Services;

namespace BillSplitService.Application.Features.Admin.GetMemberPermissions;

public sealed class GetMemberPermissionsHandler(IAccessControlRepository accessControlRepository)
{
    public async Task<Result<MemberPermissionsDto>> HandleAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        Member? member = await accessControlRepository.GetMemberAccessAsync(memberId, cancellationToken: cancellationToken);
        return member is null
            ? Result<MemberPermissionsDto>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Member was not found.")
            : Result<MemberPermissionsDto>.Success(MemberPermissionsMapper.Map(member));
    }
}

public static class MemberPermissionsMapper
{
    public static MemberPermissionsDto Map(Member member)
    {
        string[] rolePermissions = member.Role.Permissions
            .Where(item => item.Permission.IsActive)
            .OrderBy(item => item.Permission.SortOrder)
            .Select(item => item.Permission.Code)
            .ToArray();
        string[] grants = member.PermissionOverrides
            .Where(item => item.Effect == PermissionOverrideEffect.Grant && item.Permission.IsActive)
            .Select(item => item.Permission.Code)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] denies = member.PermissionOverrides
            .Where(item => item.Effect == PermissionOverrideEffect.Deny && item.Permission.IsActive)
            .Select(item => item.Permission.Code)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new MemberPermissionsDto(
            member.Id,
            member.FullName,
            member.Email,
            new MemberRoleDto(member.Role.Id, member.Role.Code, member.Role.Name),
            rolePermissions,
            grants,
            denies,
            AccessControlEvaluator.Calculate(member).Order(StringComparer.OrdinalIgnoreCase).ToArray());
    }
}

public sealed record MemberPermissionsDto(
    Guid MemberId,
    string FullName,
    string Email,
    MemberRoleDto Role,
    IReadOnlyList<string> RolePermissionCodes,
    IReadOnlyList<string> GrantedPermissionCodes,
    IReadOnlyList<string> DeniedPermissionCodes,
    IReadOnlyList<string> EffectivePermissionCodes);

public sealed record MemberRoleDto(Guid RoleId, string Code, string Name);
