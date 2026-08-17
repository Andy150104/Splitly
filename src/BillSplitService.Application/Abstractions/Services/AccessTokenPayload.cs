namespace BillSplitService.Application.Abstractions.Services;

public sealed record AccessTokenPayload(
    Guid MemberId,
    Guid SessionId,
    string TokenId,
    DateTimeOffset ExpiresAtUtc,
    string? RoleCode,
    IReadOnlySet<string> PermissionCodes);
