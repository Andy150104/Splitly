using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Features.Authentication;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Authentication.DevLogin;

public sealed class DevLoginHandler(
    IMemberRepository memberRepository,
    IAccessControlRepository accessControlRepository,
    IAuthenticationRepository authenticationRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    ISecureTokenService secureTokenService,
    IAccessTokenService accessTokenService,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "EmailRequired",
                "Email is required.");
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        Member? member = await memberRepository.GetByEmailAsync(
            normalizedEmail,
            forUpdate: true,
            cancellationToken);

        if (member is null)
        {
            return Result<Response>.Failure(
                ResultErrorType.NotFound,
                "MemberNotFound",
                "No seeded member exists for the supplied email.");
        }

        if (member.Status is MemberStatus.Blocked or MemberStatus.Deleted)
        {
            return Result<Response>.Failure(
                ResultErrorType.Forbidden,
                "AccountUnavailable",
                "The account is unavailable.");
        }

        DateTimeOffset now = clock.UtcNow;
        member.Activate(now);

        AccessTokenClaimsSnapshot tokenClaims = await AccessTokenClaimsSnapshot.CreateAsync(
            member,
            accessControlRepository,
            cancellationToken);

        string refreshToken = secureTokenService.GenerateToken();
        var session = new UserSession(
            member.Id,
            string.Empty,
            secureTokenService.Hash(refreshToken),
            now,
            now.AddMinutes(30),
            now.AddDays(30));
        string accessToken = accessTokenService.Create(
            member.Id,
            session.Id,
            tokenClaims.RoleCode,
            tokenClaims.PermissionCodes,
            now,
            session.AccessTokenExpiresAtUtc);
        session.Rotate(
            secureTokenService.Hash(accessToken),
            session.RefreshTokenHash,
            session.AccessTokenExpiresAtUtc,
            session.RefreshTokenExpiresAtUtc);

        await authenticationRepository.AddSessionAsync(session, cancellationToken);
        await auditRepository.AddAsync(
            new AuditLog(member.Id, "DevLoginSucceeded", nameof(Member), member.Id, now),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Response>.Success(new Response(
            member.FullName,
            member.Email,
            member.AvatarUrl,
            session.Id,
            accessToken,
            refreshToken,
            session.AccessTokenExpiresAtUtc,
            session.RefreshTokenExpiresAtUtc));
    }

    public sealed record Response(
        string DisplayName,
        string Email,
        string? AvatarUrl,
        Guid SessionId,
        string AccessToken,
        string RefreshToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        DateTimeOffset RefreshTokenExpiresAtUtc);
}
