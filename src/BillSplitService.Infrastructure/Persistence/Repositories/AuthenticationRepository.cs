using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence.Repositories;

internal sealed class AuthenticationRepository(BillSplitDbContext dbContext) : IAuthenticationRepository
{
    public Task<UserSession?> GetActiveSessionByAccessTokenHashAsync(
        string accessTokenHash,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                session =>
                    session.AccessTokenHash == accessTokenHash &&
                    session.RevokedAtUtc == null &&
                    session.AccessTokenExpiresAtUtc > nowUtc,
                cancellationToken);

    public Task<UserSession?> GetSessionForUpdateAsync(
        Guid sessionId,
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions.SingleOrDefaultAsync(
            session => session.Id == sessionId && session.MemberId == memberId,
            cancellationToken);

    public Task<UserSession?> GetSessionByRefreshTokenHashForUpdateAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken = default) =>
        dbContext.UserSessions.SingleOrDefaultAsync(
            session => session.RefreshTokenHash == refreshTokenHash,
            cancellationToken);

    public Task AddSessionAsync(UserSession session, CancellationToken cancellationToken = default) =>
        dbContext.UserSessions.AddAsync(session, cancellationToken).AsTask();
}
