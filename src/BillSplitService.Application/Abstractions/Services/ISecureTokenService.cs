namespace BillSplitService.Application.Abstractions.Services;

public interface ISecureTokenService
{
    string GenerateLoginCode();
    string GenerateToken();
    string Hash(string value);
    bool VerifyHash(string value, string expectedHash);
}
