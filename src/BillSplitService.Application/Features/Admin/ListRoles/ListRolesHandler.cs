using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.Admin.ListRoles;

public sealed class ListRolesHandler(IAccessControlRepository accessControlRepository)
{
    public async Task<Result<IReadOnlyList<RoleDto>>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var roles = await accessControlRepository.ListRolesAsync(cancellationToken);
        return Result<IReadOnlyList<RoleDto>>.Success(roles
            .Select(role => new RoleDto(
                role.Id,
                role.Code,
                role.Name,
                role.Description,
                role.IsSystem,
                role.Permissions
                    .Where(item => item.Permission.IsActive)
                    .OrderBy(item => item.Permission.SortOrder)
                    .Select(item => item.Permission.Code)
                    .ToArray()))
            .ToArray());
    }
}

public sealed record RoleDto(
    Guid RoleId,
    string Code,
    string Name,
    string Description,
    bool IsSystem,
    IReadOnlyList<string> DefaultPermissionCodes);
