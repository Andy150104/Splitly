namespace BillSplitService.Application.Abstractions.Services;

public interface IAccessTokenService
{
    string Create(
        Guid memberId,
        Guid sessionId,
        string roleCode,
        IReadOnlyCollection<string> permissionCodes,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc);

    AccessTokenPayload? Validate(string token);
}
