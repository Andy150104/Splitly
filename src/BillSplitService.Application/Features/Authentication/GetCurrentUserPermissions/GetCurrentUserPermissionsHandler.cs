using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Features.Admin.GetMemberPermissions;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Authentication.GetCurrentUserPermissions;

public sealed class GetCurrentUserPermissionsHandler(IAccessControlRepository accessControlRepository)
{
    public async Task<Result<MemberPermissionsDto>> HandleAsync(Guid currentMemberId, CancellationToken cancellationToken = default)
    {
        Member? member = await accessControlRepository.GetMemberAccessAsync(currentMemberId, cancellationToken: cancellationToken);
        return member is null
            ? Result<MemberPermissionsDto>.Failure(ResultErrorType.NotFound, "MemberNotFound", "Current member was not found.")
            : Result<MemberPermissionsDto>.Success(MemberPermissionsMapper.Map(member));
    }
}
