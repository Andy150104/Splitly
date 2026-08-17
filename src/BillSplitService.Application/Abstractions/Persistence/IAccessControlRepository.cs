using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IAccessControlRepository
{
    Task<IReadOnlyList<Permission>> ListPermissionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccessRole>> ListRolesAsync(CancellationToken cancellationToken = default);
    Task<AccessRole?> GetRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<Member?> GetMemberAccessAsync(Guid memberId, bool forUpdate = false, CancellationToken cancellationToken = default);
    Task<IReadOnlySet<string>> GetEffectivePermissionCodesAsync(Guid memberId, CancellationToken cancellationToken = default);
}
