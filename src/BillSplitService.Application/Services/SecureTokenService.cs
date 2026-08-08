using System.Security.Cryptography;
using System.Text;
using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Application.Services;

internal sealed class SecureTokenService : ISecureTokenService
{
    private const string LoginCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string GenerateLoginCode()
    {
        Span<char> code = stackalloc char[8];
        for (var index = 0; index < code.Length; index++)
        {
            code[index] = LoginCodeAlphabet[RandomNumberGenerator.GetInt32(LoginCodeAlphabet.Length)];
        }

        return new string(code);
    }

    public string GenerateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public string Hash(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    public bool VerifyHash(string value, string expectedHash) =>
        CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(Hash(value)),
            Convert.FromHexString(expectedHash));
}
