using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Administration.ChangeUserAccess;
using BillSplitService.Application.Features.Administration.ListUsers;
using BillSplitService.Application.Features.Admin.UpdateMemberRole;
using BillSplitService.Application.Features.Admin.UpdateMemberPermissions;
using BillSplitService.Application.Features.Admin.GetMemberPermissions;
using BillSplitService.Application.Features.Admin.ListPermissions;
using BillSplitService.Application.Features.Admin.ListRoles;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize]
[Route("api/admin/users")]
public sealed class AdminUsersController(
    ListUsersHandler listUsersHandler,
    ChangeUserAccessHandler changeUserAccessHandler,
    UpdateMemberRoleHandler updateMemberRoleHandler,
    UpdateMemberPermissionsHandler updateMemberPermissionsHandler,
    GetMemberPermissionsHandler getMemberPermissionsHandler,
    ListPermissionsHandler listPermissionsHandler,
    ListRolesHandler listRolesHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Lists users for administration.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.UsersReadPolicy)]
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
    /// Lists active privileges from the database for the permission editor.
    /// </summary>
    [HttpGet("permissions")]
    [Authorize(Policy = AuthorizationConstants.PermissionsReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyList<PermissionDto>>>> ListPermissionsAsync(
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(
            token => listPermissionsHandler.HandleAsync(token),
            cancellationToken);

    /// <summary>
    /// Lists roles and each role's default privileges from the database.
    /// </summary>
    [HttpGet("roles")]
    [Authorize(Policy = AuthorizationConstants.RolesReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyList<RoleDto>>>> ListRolesAsync(
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(listRolesHandler.HandleAsync, cancellationToken);

    /// <summary>
    /// Gets the custom and effective permissions of a specific user.
    /// </summary>
    [HttpGet("{memberId:guid}/permissions")]
    [Authorize(Policy = AuthorizationConstants.UsersReadPermissionsPolicy)]
    public Task<ActionResult<ApiResponse<MemberPermissionsDto>>> GetMemberPermissionsAsync(
        Guid memberId,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => getMemberPermissionsHandler.HandleAsync(memberId, token),
            cancellationToken);

    /// <summary>
    /// Changes a user's role or blocked status.
    /// </summary>
    [HttpPut("{memberId:guid}/access")]
    [Authorize(Policy = AuthorizationConstants.UsersUpdateAccessPolicy)]
    public Task<ActionResult<ApiResponse<ChangeUserAccessHandler.Response>>> ChangeAccessAsync(
        Guid memberId,
        ChangeAccessRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => changeUserAccessHandler.HandleAsync(
                User.GetRequiredMemberId(),
                memberId,
                request.Blocked,
                request.RoleId,
                token),
            cancellationToken);

    /// <summary>
    /// Sets a member's role and resets user-specific overrides to that role's defaults.
    /// </summary>
    [HttpPatch("{memberId:guid}/role")]
    [Authorize(Policy = AuthorizationConstants.UsersUpdateRolePolicy)]
    public Task<ActionResult<ApiResponse<MemberPermissionsDto>>> UpdateRoleAsync(
        Guid memberId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => updateMemberRoleHandler.HandleAsync(User.GetRequiredMemberId(), memberId, request.RoleId, token),
            cancellationToken);

    /// <summary>
    /// Customizes fine-grained privileges/permissions for a specific user.
    /// </summary>
    [HttpPatch("{memberId:guid}/permissions")]
    [Authorize(Policy = AuthorizationConstants.UsersUpdatePermissionsPolicy)]
    public Task<ActionResult<ApiResponse<MemberPermissionsDto>>> UpdatePermissionsAsync(
        Guid memberId,
        UpdatePermissionsRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => updateMemberPermissionsHandler.HandleAsync(
                User.GetRequiredMemberId(),
                memberId,
                request.EffectivePermissionCodes,
                token),
            cancellationToken);

    public sealed record ChangeAccessRequest(
        [property: Description("True blocks the account; false keeps or restores active access.")]
        bool Blocked,
        [property: Description("Role id returned by GET /api/admin/users/roles.")]
        Guid RoleId);

    public sealed record UpdateRoleRequest(
        [property: Description("Role id returned by GET /api/admin/users/roles. Changing role clears existing user overrides.")]
        Guid RoleId);

    public sealed record UpdatePermissionsRequest(
        [property: Description("Complete list of effective permission codes selected by the UI. The backend derives GRANT and DENY overrides relative to the role defaults.")]
        [Required] List<string> EffectivePermissionCodes);
}
