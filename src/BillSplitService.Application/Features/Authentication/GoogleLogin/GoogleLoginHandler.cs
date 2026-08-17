using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Features.Authentication;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Authentication.GoogleLogin;

public sealed class GoogleLoginHandler(
    IGoogleIdentityVerifier googleIdentityVerifier,
    IMemberRepository memberRepository,
    IAccessControlRepository accessControlRepository,
    IAuthenticationRepository authenticationRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    ISecureTokenService secureTokenService,
    IAccessTokenService accessTokenService,
    IAdministratorBootstrapPolicy administratorBootstrapPolicy,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        GoogleIdentity? identity = await googleIdentityVerifier.VerifyAsync(idToken, cancellationToken);
        if (identity is null || !identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email))
        {
            return Result<Response>.Failure(
                ResultErrorType.Validation,
                "InvalidGoogleIdToken",
                "The Google ID token is invalid or its email is not verified.");
        }

        string normalizedEmail = identity.Email.Trim().ToLowerInvariant();
        Member? member = await memberRepository.GetByGoogleSubjectAsync(
            identity.Subject,
            forUpdate: true,
            cancellationToken);
        member ??= await memberRepository.GetByEmailAsync(normalizedEmail, forUpdate: true, cancellationToken);

        if (member?.Status is MemberStatus.Blocked or MemberStatus.Deleted)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "AccountUnavailable", "The account is unavailable.");
        }

        if (member is null)
        {
            member = Member.CreatePending(normalizedEmail);
            await memberRepository.AddAsync(member, cancellationToken);
        }

        try
        {
            member.LinkGoogleIdentity(identity.Subject, identity.DisplayName, identity.PictureUrl);
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "GoogleIdentityConflict", exception.Message);
        }

        DateTimeOffset now = clock.UtcNow;
        member.Activate(now);
        if (administratorBootstrapPolicy.ShouldBeAdministrator(normalizedEmail))
        {
            member.PromoteToAdministrator();
            member.ReplacePermissionOverrides([]);
        }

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
            now.AddMinutes(15),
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
            new AuditLog(member.Id, "GoogleLoginSucceeded", nameof(Member), member.Id, now),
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
