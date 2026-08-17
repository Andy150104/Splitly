using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Features.Authentication;
using BillSplitService.Application.Features.Authentication.GoogleLogin;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;

namespace BillSplitService.Application.Features.Authentication.VerifyLoginCode;

public sealed class VerifyLoginCodeHandler(
    IRepository<LoginCode> loginCodeRepository,
    IMemberRepository memberRepository,
    IAccessControlRepository accessControlRepository,
    IAuthenticationRepository authenticationRepository,
    ISecureTokenService secureTokenService,
    IAccessTokenService accessTokenService,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<GoogleLoginHandler.Response>> HandleAsync(
        string email,
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            return Result<GoogleLoginHandler.Response>.Failure(
                ResultErrorType.Validation,
                "InvalidInput",
                "Email and login code are required.");
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        DateTimeOffset now = clock.UtcNow;

        var specification = new ActiveLoginCodesSpecification(normalizedEmail, now);
        IReadOnlyList<LoginCode> codes = await loginCodeRepository.ListAsync(specification, cancellationToken);

        LoginCode? validCode = codes.FirstOrDefault(item => item.IsValid(code, now));
        if (validCode is null)
        {
            return Result<GoogleLoginHandler.Response>.Failure(
                ResultErrorType.Forbidden,
                "InvalidOrExpiredCode",
                "The login code is invalid or has expired.");
        }

        validCode.MarkUsed(now);

        Member? member = await memberRepository.GetByEmailAsync(normalizedEmail, cancellationToken: cancellationToken);
        if (member is null)
        {
            member = Member.CreatePending(normalizedEmail);
            await memberRepository.AddAsync(member, cancellationToken);
        }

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
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<GoogleLoginHandler.Response>.Success(new GoogleLoginHandler.Response(
            member.FullName,
            member.Email,
            member.AvatarUrl,
            session.Id,
            accessToken,
            refreshToken,
            session.AccessTokenExpiresAtUtc,
            session.RefreshTokenExpiresAtUtc));
    }

    private sealed class ActiveLoginCodesSpecification : Specification<LoginCode>
    {
        public ActiveLoginCodesSpecification(string email, DateTimeOffset now)
            : base(item => item.Email == email && !item.IsUsed && item.ExpiresAtUtc >= now)
        {
        }
    }
}
