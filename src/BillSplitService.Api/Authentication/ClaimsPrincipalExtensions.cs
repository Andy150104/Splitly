using System.Security.Claims;

namespace BillSplitService.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredMemberId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated member ID is missing."));

    public static Guid GetRequiredSessionId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(AuthenticationConstants.SessionIdClaim)
            ?? throw new InvalidOperationException("Authenticated session ID is missing."));
}
