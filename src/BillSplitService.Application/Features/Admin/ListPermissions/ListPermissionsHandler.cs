using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.Admin.ListPermissions;

public sealed class ListPermissionsHandler(IAccessControlRepository accessControlRepository)
{
    public async Task<Result<IReadOnlyList<PermissionDto>>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var permissions = await accessControlRepository.ListPermissionsAsync(cancellationToken);
        return Result<IReadOnlyList<PermissionDto>>.Success(permissions
            .Select(permission => new PermissionDto(
                permission.Id,
                permission.Code,
                permission.Name,
                permission.Description,
                permission.GroupCode,
                permission.GroupName,
                permission.SortOrder))
            .ToArray());
    }
}

public sealed record PermissionDto(
    Guid PermissionId,
    string Code,
    string Name,
    string Description,
    string GroupCode,
    string GroupName,
    int SortOrder);
