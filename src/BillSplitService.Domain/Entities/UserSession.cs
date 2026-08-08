using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class UserSession : BaseEntity, IAggregateRoot
{
    private UserSession()
    {
    }

    public UserSession(
        Guid memberId,
        string accessTokenHash,
        string refreshTokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset accessTokenExpiresAtUtc,
        DateTimeOffset refreshTokenExpiresAtUtc)
    {
        MemberId = memberId;
        AccessTokenHash = accessTokenHash;
        RefreshTokenHash = refreshTokenHash;
        CreatedAtUtc = createdAtUtc;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        RefreshTokenExpiresAtUtc = refreshTokenExpiresAtUtc;
    }

    public Guid MemberId { get; private set; }
    public string AccessTokenHash { get; private set; } = string.Empty;
    public string RefreshTokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset AccessTokenExpiresAtUtc { get; private set; }
    public DateTimeOffset RefreshTokenExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsAccessTokenActive(DateTimeOffset nowUtc) =>
        RevokedAtUtc is null && AccessTokenExpiresAtUtc > nowUtc;

    public bool CanRefresh(string refreshTokenHash, DateTimeOffset nowUtc) =>
        RevokedAtUtc is null &&
        RefreshTokenExpiresAtUtc > nowUtc &&
        RefreshTokenHash == refreshTokenHash;

    public void Rotate(
        string accessTokenHash,
        string refreshTokenHash,
        DateTimeOffset accessTokenExpiresAtUtc,
        DateTimeOffset refreshTokenExpiresAtUtc)
    {
        if (RevokedAtUtc is not null)
        {
            throw new InvalidOperationException("A revoked session cannot be refreshed.");
        }

        AccessTokenHash = accessTokenHash;
        RefreshTokenHash = refreshTokenHash;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        RefreshTokenExpiresAtUtc = refreshTokenExpiresAtUtc;
    }

    public void Revoke(DateTimeOffset revokedAtUtc) => RevokedAtUtc ??= revokedAtUtc;
}
