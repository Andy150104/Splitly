using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;

namespace BillSplitService.Infrastructure.Authentication;

internal sealed class GoogleIdentityVerifier(IConfiguration configuration) : IGoogleIdentityVerifier
{
    public async Task<GoogleIdentity?> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        string? clientId = configuration["Authentication:Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException("Google authentication client ID is not configured.");
        }

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [clientId]
            };
            GoogleJsonWebSignature.Payload payload = await GoogleJsonWebSignature
                .ValidateAsync(idToken, settings)
                .WaitAsync(cancellationToken);

            return new GoogleIdentity(
                payload.Subject,
                payload.Email,
                payload.EmailVerified,
                payload.Name,
                payload.Picture);
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
