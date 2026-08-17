using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Authentication.Logout;
using BillSplitService.Application.Features.Authentication.RefreshSession;
using BillSplitService.Application.Features.Authentication.GoogleLogin;
using BillSplitService.Application.Features.Authentication.DevLogin;
using BillSplitService.Application.Features.Authentication.SendLoginCode;
using BillSplitService.Application.Features.Authentication.VerifyLoginCode;
using BillSplitService.Application.Features.Authentication.GetCurrentUserPermissions;
using BillSplitService.Application.Features.Admin.GetMemberPermissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using BillSplitService.Api.Authorization;

namespace BillSplitService.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(
    GoogleLoginHandler googleLoginHandler,
    DevLoginHandler devLoginHandler,
    SendLoginCodeHandler sendLoginCodeHandler,
    VerifyLoginCodeHandler verifyLoginCodeHandler,
    GetCurrentUserPermissionsHandler getCurrentUserPermissionsHandler,
    RefreshSessionHandler refreshSessionHandler,
    LogoutHandler logoutHandler,
    IWebHostEnvironment environment) : AbstractApiAsyncController
{
    /// <summary>
    /// Logs in with a Google Identity Services ID token.
    /// </summary>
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
    /// Sends a 10-character login code (OTP passcode) to user's email.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("send-login-code")]
    public Task<ActionResult<ApiResponse<bool>>> SendLoginCodeAsync(
        SendLoginCodeRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => sendLoginCodeHandler.HandleAsync(request.Email, token),
            cancellationToken);

    /// <summary>
    /// Verifies email login code and authenticates user.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("verify-login-code")]
    public Task<ActionResult<ApiResponse<GoogleLoginHandler.Response>>> VerifyLoginCodeAsync(
        VerifyLoginCodeRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => verifyLoginCodeHandler.HandleAsync(request.Email, request.Code, token),
            cancellationToken);

    /// <summary>
    /// Gets the current logged-in user's role and effective permissions.
    /// </summary>
    [Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
    [HttpGet("me/permissions")]
    public Task<ActionResult<ApiResponse<MemberPermissionsDto>>> GetMyPermissionsAsync(CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => getCurrentUserPermissionsHandler.HandleAsync(User.GetRequiredMemberId(), token),
            cancellationToken);

    /// <summary>
    /// Logs in as a seeded user for local development.
    /// </summary>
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
    [Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
    [HttpPost("logout")]
    public Task<ActionResult<ApiResponse<bool>>> LogoutAsync(CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => logoutHandler.HandleAsync(User.GetRequiredMemberId(), User.GetRequiredSessionId(), token),
            cancellationToken);

    public sealed record GoogleLoginRequest(
        [property: Description("Google ID token from Google Identity Services response.credential.")]
        [Required, MaxLength(8192)] string IdToken);

    public sealed record SendLoginCodeRequest(
        [property: Description("User email address to receive magic login passcode.")]
        [Required, EmailAddress, MaxLength(320)] string Email);

    public sealed record VerifyLoginCodeRequest(
        [property: Description("User email address.")]
        [Required, EmailAddress, MaxLength(320)] string Email,
        [property: Description("10-character passcode sent to email.")]
        [Required, MaxLength(64)] string Code);

    public sealed record DevLoginRequest(
        [property: Description("Seeded member email to login as, for example admin@example.com.")]
        [Required, EmailAddress, MaxLength(320)] string Email);

    public sealed record RefreshSessionRequest(
        [property: Description("Opaque refresh token returned by login or a previous refresh call.")]
        [Required, MaxLength(256)] string RefreshToken);
}
