using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Authentication.Logout;
using BillSplitService.Application.Features.Authentication.RefreshSession;
using BillSplitService.Application.Features.Authentication.GoogleLogin;
using BillSplitService.Application.Features.Authentication.DevLogin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using BillSplitService.Api.Authorization;

namespace BillSplitService.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(
    GoogleLoginHandler googleLoginHandler,
    DevLoginHandler devLoginHandler,
    RefreshSessionHandler refreshSessionHandler,
    LogoutHandler logoutHandler,
    IWebHostEnvironment environment) : AbstractApiAsyncController
{
    /// <summary>
    /// Logs in with a Google Identity Services ID token.
    /// </summary>
    /// <remarks>
    /// Use this endpoint in production login flows. The frontend sends the Google ID token from
    /// Google Sign-In, and the API returns an encrypted JWE access token plus an opaque refresh token.
    /// </remarks>
    [AllowAnonymous]
    [EnableRateLimiting("google-login")]
    [HttpPost("google")]
    public Task<ActionResult<ApiResponse<GoogleLoginHandler.Response>>> GoogleLoginAsync(
        GoogleLoginRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => googleLoginHandler.HandleAsync(request.IdToken, token),
            cancellationToken);

    /// <summary>
    /// Logs in as a seeded user for local development.
    /// </summary>
    /// <remarks>
    /// Development-only endpoint for testing protected APIs before a Google frontend exists.
    /// Use seeded emails such as admin@example.com. This endpoint returns 404 outside Development.
    /// </remarks>
    [AllowAnonymous]
    [HttpPost("dev-login")]
    public Task<ActionResult<ApiResponse<DevLoginHandler.Response>>> DevLoginAsync(
        DevLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return Task.FromResult<ActionResult<ApiResponse<DevLoginHandler.Response>>>(NotFound());
        }

        return HandleResultAsync(
            token => devLoginHandler.HandleAsync(request.Email, token),
            cancellationToken);
    }

    /// <summary>
    /// Refreshes an internal session.
    /// </summary>
    /// <remarks>
    /// Exchanges a valid refresh token for a new access token and refresh token. The old refresh
    /// token is rotated and should be discarded by the client.
    /// </remarks>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public Task<ActionResult<ApiResponse<RefreshSessionHandler.Response>>> RefreshAsync(
        RefreshSessionRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => refreshSessionHandler.HandleAsync(request.RefreshToken, token),
            cancellationToken);

    /// <summary>
    /// Logs out the current session.
    /// </summary>
    /// <remarks>
    /// Revokes the authenticated session represented by the Bearer access token.
    /// </remarks>
    [Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
    [HttpPost("logout")]
    public Task<ActionResult<ApiResponse<bool>>> LogoutAsync(CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => logoutHandler.HandleAsync(User.GetRequiredMemberId(), User.GetRequiredSessionId(), token),
            cancellationToken);

    /// <summary>Request body for Google login.</summary>
    public sealed record GoogleLoginRequest(
        [property: Description("Google ID token from Google Identity Services response.credential.")]
        [Required, MaxLength(8192)] string IdToken);

    /// <summary>Request body for development login.</summary>
    public sealed record DevLoginRequest(
        [property: Description("Seeded member email to login as, for example admin@example.com.")]
        [Required, EmailAddress, MaxLength(320)] string Email);

    /// <summary>Request body for refreshing a session.</summary>
    public sealed record RefreshSessionRequest(
        [property: Description("Opaque refresh token returned by login or a previous refresh call.")]
        [Required, MaxLength(256)] string RefreshToken);
}
