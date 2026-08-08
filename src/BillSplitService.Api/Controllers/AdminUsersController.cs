using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Administration.ChangeUserAccess;
using BillSplitService.Application.Features.Administration.ListUsers;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AdministratorPolicy)]
[Route("api/admin/users")]
public sealed class AdminUsersController(
    ListUsersHandler listUsersHandler,
    ChangeUserAccessHandler changeUserAccessHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Lists users for administration.
    /// </summary>
    /// <remarks>
    /// Administrator-only endpoint. Supports search by text, optional status filter and pagination.
    /// </remarks>
    [HttpGet]
    public Task<ActionResult<ApiResponse<PagedResult<ListUsersHandler.Item>>>> ListAsync(
        [FromQuery] string? search = null,
        [FromQuery] MemberStatus? status = null,
        [FromQuery, Range(1, int.MaxValue)] int pageNumber = 1,
        [FromQuery, Range(1, PageRequest.MaximumPageSize)] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(
            token => listUsersHandler.HandleAsync(search?.Trim(), status, new PageRequest(pageNumber, pageSize), token),
            cancellationToken);

    /// <summary>
    /// Changes a user's role or blocked status.
    /// </summary>
    /// <remarks>
    /// Administrator-only endpoint. The API prevents an administrator from blocking or demoting
    /// themselves to avoid losing the last admin session accidentally.
    /// </remarks>
    [HttpPut("{memberId:guid}/access")]
    public Task<ActionResult<ApiResponse<ChangeUserAccessHandler.Response>>> ChangeAccessAsync(
        Guid memberId,
        ChangeAccessRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => changeUserAccessHandler.HandleAsync(
                User.GetRequiredMemberId(),
                memberId,
                request.Blocked,
                request.Role,
                token),
            cancellationToken);

    /// <summary>Request body for changing user access.</summary>
    public sealed record ChangeAccessRequest(
        [property: Description("True blocks the account; false keeps or restores active access.")]
        bool Blocked,
        [property: Description("System role to assign. Use Administrator for admin users, User for normal users.")]
        MemberRole Role);
}
