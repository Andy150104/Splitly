using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class MemberRepository(BillSplitDbContext dbContext)
    : Repository<Member>(dbContext), IMemberRepository
{
    public Task<Member?> GetByGoogleSubjectAsync(
        string googleSubject,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Member> query = DbContext.Members
            .Include(member => member.PermissionOverrides)
            .ThenInclude(item => item.Permission);
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(member => member.GoogleSubject == googleSubject, cancellationToken);
    }

    public Task<Member?> GetByEmailAsync(
        string normalizedEmail,
        bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Member> query = DbContext.Members
            .Include(member => member.PermissionOverrides)
            .ThenInclude(item => item.Permission);
        if (!forUpdate)
        {
            query = query.AsNoTracking();
        }

        return query.SingleOrDefaultAsync(
            member => member.Email == normalizedEmail,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<Member>> GetByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default) =>
        await DbContext.Members
            .Where(member => normalizedEmails.Contains(member.Email))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Member>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        await DbContext.Members
            .Where(member => ids.Contains(member.Id))
            .ToArrayAsync(cancellationToken);
}
