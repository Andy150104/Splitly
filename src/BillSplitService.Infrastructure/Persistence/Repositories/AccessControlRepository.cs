using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using BillSplitService.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class AccessControlRepository(BillSplitDbContext dbContext) : IAccessControlRepository
{
    public async Task<IReadOnlyList<Permission>> ListPermissionsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AsNoTracking()
            .Where(permission => permission.IsActive)
            .OrderBy(permission => permission.SortOrder)
            .ThenBy(permission => permission.Code)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AccessRole>> ListRolesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.AccessRoles.AsNoTracking()
            .Include(role => role.Permissions)
            .ThenInclude(item => item.Permission)
            .Where(role => role.IsActive)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);

    public Task<AccessRole?> GetRoleAsync(Guid roleId, CancellationToken cancellationToken = default) =>
        dbContext.AccessRoles.AsNoTracking()
            .Include(role => role.Permissions)
            .ThenInclude(item => item.Permission)
            .SingleOrDefaultAsync(role => role.Id == roleId && role.IsActive, cancellationToken);

    public Task<Member?> GetMemberAccessAsync(Guid memberId, bool forUpdate = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Member> query = dbContext.Members
            .Include(member => member.Role)
                .ThenInclude(role => role.Permissions)
                    .ThenInclude(item => item.Permission)
            .Include(member => member.PermissionOverrides)
                .ThenInclude(item => item.Permission);

        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(member => member.Id == memberId, cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetEffectivePermissionCodesAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        Member? member = await GetMemberAccessAsync(memberId, cancellationToken: cancellationToken);
        return member is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : AccessControlEvaluator.Calculate(member);
    }
}
