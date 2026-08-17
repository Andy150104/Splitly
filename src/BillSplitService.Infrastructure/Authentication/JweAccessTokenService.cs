using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BillSplitService.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BillSplitService.Infrastructure.Authentication;

internal sealed class JweAccessTokenService(
    IConfiguration configuration,
    IHostEnvironment environment)
    : IAccessTokenService
{
    private const string TokenIdClaim = JwtRegisteredClaimNames.Jti;
    private const string SessionIdClaim = "session_id";
    private const string RoleClaim = "role";
    private const string PermissionClaim = "permission";
    private readonly JsonWebTokenHandler tokenHandler = new();

    public string Create(
        Guid memberId,
        Guid sessionId,
        string roleCode,
        IReadOnlyCollection<string> permissionCodes,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleCode);

        Claim[] claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, memberId.ToString()),
            new Claim(SessionIdClaim, sessionId.ToString()),
            new Claim(TokenIdClaim, Guid.NewGuid().ToString()),
            new Claim(RoleClaim, roleCode),
            .. permissionCodes
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .Select(code => new Claim(PermissionClaim, code))
        ];

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = issuedAtUtc.UtcDateTime,
            NotBefore = issuedAtUtc.UtcDateTime,
            Expires = expiresAtUtc.UtcDateTime,
            Subject = new ClaimsIdentity(claims),
            EncryptingCredentials = new EncryptingCredentials(
                EncryptionKey,
                SecurityAlgorithms.Aes256KW,
                SecurityAlgorithms.Aes256CbcHmacSha512)
        };

        return tokenHandler.CreateToken(descriptor);
    }

    public AccessTokenPayload? Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        TokenValidationResult result = tokenHandler
            .ValidateTokenAsync(token, ValidationParameters)
            .GetAwaiter()
            .GetResult();

        if (!result.IsValid || result.ClaimsIdentity is null)
        {
            return null;
        }

        string? memberIdValue = result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        string? sessionIdValue = result.ClaimsIdentity.FindFirst(SessionIdClaim)?.Value;
        string? tokenId = result.ClaimsIdentity.FindFirst(TokenIdClaim)?.Value;
        string? expiresAtValue = result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
        string? roleCode = result.ClaimsIdentity.FindFirst(RoleClaim)?.Value;
        IReadOnlySet<string> permissionCodes = result.ClaimsIdentity
            .FindAll(PermissionClaim)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!Guid.TryParse(memberIdValue, out Guid memberId) ||
            !Guid.TryParse(sessionIdValue, out Guid sessionId) ||
            string.IsNullOrWhiteSpace(tokenId) ||
            !long.TryParse(expiresAtValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out long expiresAtUnixSeconds))
        {
            return null;
        }

        return new AccessTokenPayload(
            memberId,
            sessionId,
            tokenId,
            DateTimeOffset.FromUnixTimeSeconds(expiresAtUnixSeconds),
            roleCode,
            permissionCodes);
    }

    private TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = false,
        RequireSignedTokens = false,
        RequireExpirationTime = true,
        TokenDecryptionKey = EncryptionKey,
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    private string Issuer =>
        configuration["Authentication:AccessToken:Issuer"] ?? "BillSplitService";

    private string Audience =>
        configuration["Authentication:AccessToken:Audience"] ?? "BillSplitService.Api";

    private SymmetricSecurityKey EncryptionKey => new(ResolveEncryptionKey());

    private byte[] ResolveEncryptionKey()
    {
        string? configuredKey = configuration["Authentication:AccessToken:EncryptionKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            byte[] key = Convert.FromBase64String(configuredKey);
            if (key.Length != 32)
            {
                throw new InvalidOperationException("Authentication:AccessToken:EncryptionKey must be a base64 encoded 32-byte key.");
            }

            return key;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Authentication:AccessToken:EncryptionKey is required outside Development.");
        }

        return SHA256.HashData(Encoding.UTF8.GetBytes("BillSplitService development-only JWE access token key."));
    }
}
