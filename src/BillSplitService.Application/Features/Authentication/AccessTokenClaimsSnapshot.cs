using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Services;

namespace BillSplitService.Application.Features.Authentication;

internal sealed record AccessTokenClaimsSnapshot(
    string RoleCode,
    IReadOnlySet<string> PermissionCodes)
{
    public static async Task<AccessTokenClaimsSnapshot> CreateAsync(
        Member member,
        IAccessControlRepository accessControlRepository,
        CancellationToken cancellationToken)
    {
        AccessRole? role = await accessControlRepository.GetRoleAsync(member.RoleId, cancellationToken);
        if (role is null)
        {
            throw new InvalidOperationException("The member's access role is unavailable.");
        }

        return new AccessTokenClaimsSnapshot(
            role.Code,
            AccessControlEvaluator.Calculate(role, member.PermissionOverrides));
    }
}
