using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Abstractions.Persistence;

public interface IAuthenticationRepository
{
    Task<UserSession?> GetActiveSessionByAccessTokenHashAsync(
        string accessTokenHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default);

    Task<UserSession?> GetSessionForUpdateAsync(
        Guid sessionId,
        Guid memberId,
        CancellationToken cancellationToken = default);

    Task<UserSession?> GetSessionByRefreshTokenHashForUpdateAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken = default);

    Task AddSessionAsync(UserSession session, CancellationToken cancellationToken = default);
}
