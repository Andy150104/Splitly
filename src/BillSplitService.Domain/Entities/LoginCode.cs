using System.Security.Cryptography;
using System.Text;
using BillSplitService.Domain.Common;

namespace BillSplitService.Domain.Entities;

public sealed class LoginCode : AuditableEntity, IAggregateRoot
{
    private LoginCode()
    {
    }

    public LoginCode(string email, string code, DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        Email = email.Trim().ToLowerInvariant();
        Code = code.Trim();
        CodeHash = HashCode(Code);
        ExpiresAtUtc = expiresAtUtc;
        IsUsed = false;
    }

    public string Email { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string CodeHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }

    public bool IsValid(string inputCode, DateTimeOffset now) =>
        !IsUsed && now <= ExpiresAtUtc && string.Equals(Code, inputCode.Trim(), StringComparison.OrdinalIgnoreCase);

    public void MarkUsed(DateTimeOffset usedAtUtc)
    {
        IsUsed = true;
        UsedAtUtc = usedAtUtc;
    }

    public static string HashCode(string rawCode) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawCode.Trim()))).ToLowerInvariant();
}
