namespace BillSplitService.Application.Abstractions.Services;

public interface IAccessTokenService
{
    string Create(
        Guid memberId,
        Guid sessionId,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc);

    AccessTokenPayload? Validate(string token);
}
