using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Features.Authentication;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Authentication.RefreshSession;

public sealed class RefreshSessionHandler(
    IAuthenticationRepository authenticationRepository,
    IAccessControlRepository accessControlRepository,
    IUnitOfWork unitOfWork,
    ISecureTokenService secureTokenService,
    IAccessTokenService accessTokenService,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        string refreshTokenHash = secureTokenService.Hash(refreshToken);
        var session = await authenticationRepository.GetSessionByRefreshTokenHashForUpdateAsync(
            refreshTokenHash,
            cancellationToken);
        DateTimeOffset now = clock.UtcNow;
        if (session is null || !session.CanRefresh(refreshTokenHash, now))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidRefreshToken",
                "The refresh token is invalid or expired.");
        }

        Member? member = await accessControlRepository.GetMemberAccessAsync(
            session.MemberId,
            cancellationToken: cancellationToken);
        if (member is null || member.Status != MemberStatus.Active)
        {
            return Result<Response>.Failure(
                ResultErrorType.Forbidden,
                "AccountUnavailable",
                "The account is unavailable.");
        }

        AccessTokenClaimsSnapshot tokenClaims = await AccessTokenClaimsSnapshot.CreateAsync(
            member,
            accessControlRepository,
            cancellationToken);

        string newRefreshToken = secureTokenService.GenerateToken();
        DateTimeOffset newAccessTokenExpiresAtUtc = now.AddMinutes(15);
        string newAccessToken = accessTokenService.Create(
            session.MemberId,
            session.Id,
            tokenClaims.RoleCode,
            tokenClaims.PermissionCodes,
            now,
            newAccessTokenExpiresAtUtc);
        session.Rotate(
            secureTokenService.Hash(newAccessToken),
            secureTokenService.Hash(newRefreshToken),
            newAccessTokenExpiresAtUtc,
            now.AddDays(30));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            session.Id,
            newAccessToken,
            newRefreshToken,
            session.AccessTokenExpiresAtUtc,
            session.RefreshTokenExpiresAtUtc));
    }

    public sealed record Response(
        Guid SessionId,
        string AccessToken,
        string RefreshToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        DateTimeOffset RefreshTokenExpiresAtUtc);
}
