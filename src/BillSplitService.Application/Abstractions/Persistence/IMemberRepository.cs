using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IMemberRepository : IRepository<Member>
{
    Task<Member?> GetByGoogleSubjectAsync(
        string googleSubject,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<Member?> GetByEmailAsync(
        string normalizedEmail,
        bool forUpdate = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Member>> GetByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Member>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}
