using System.Security.Claims;
using System.Text.Encodings.Web;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Api.Authentication;

public sealed class OpaqueTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAuthenticationRepository authenticationRepository,
    IAccessControlRepository accessControlRepository,
    ISecureTokenService secureTokenService,
    IAccessTokenService accessTokenService,
    IClock clock)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string authorization = Request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        string token = authorization["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.Fail("Bearer token is missing.");
        }

        AccessTokenPayload? tokenPayload = accessTokenService.Validate(token);
        if (tokenPayload is null)
        {
            return AuthenticateResult.Fail("Bearer token is invalid or expired.");
        }

        var session = await authenticationRepository.GetActiveSessionByAccessTokenHashAsync(
            secureTokenService.Hash(token),
            clock.UtcNow,
            Context.RequestAborted);
        if (session is null ||
            session.Id != tokenPayload.SessionId ||
            session.MemberId != tokenPayload.MemberId)
        {
            return AuthenticateResult.Fail("Bearer token is invalid or expired.");
        }

        var member = await accessControlRepository.GetMemberAccessAsync(session.MemberId, cancellationToken: Context.RequestAborted);
        if (member is null || member.Status != MemberStatus.Active)
        {
            return AuthenticateResult.Fail("The account is unavailable.");
        }

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, session.MemberId.ToString()),
            new(ClaimTypes.Email, member.Email),
            new(ClaimTypes.Role, member.Role.Code),
            new(AuthenticationConstants.SessionIdClaim, session.Id.ToString())
        ];
        claims = claims
            .Concat(BillSplitService.Domain.Services.AccessControlEvaluator.Calculate(member)
                .Select(code => new Claim(AuthenticationConstants.PermissionClaim, code)))
            .ToArray();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
