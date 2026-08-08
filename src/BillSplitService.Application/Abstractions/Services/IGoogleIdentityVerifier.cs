using BillSplitService.Application.Models;

namespace BillSplitService.Application.Abstractions.Services;

public interface IGoogleIdentityVerifier
{
    Task<GoogleIdentity?> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default);
}
