using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Groups.AddGroupMembers;
using BillSplitService.Application.Features.Groups.CloseGroup;
using BillSplitService.Application.Features.Groups.CreateGroup;
using BillSplitService.Application.Features.Groups.GetGroup;
using BillSplitService.Application.Features.Groups.ListGroups;
using BillSplitService.Application.Features.Groups.RemoveGroupMember;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BillSplitService.Api.Authorization;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/groups")]
public sealed class GroupsController(
    CreateGroupHandler createGroupHandler,
    AddGroupMembersHandler addGroupMembersHandler,
    ListGroupsHandler listGroupsHandler,
    GetGroupHandler getGroupHandler,
    RemoveGroupMemberHandler removeGroupMemberHandler,
    CloseGroupHandler closeGroupHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Creates a group for splitting bills with recurring members.
    /// </summary>
    /// <remarks>
    /// The authenticated user becomes the group owner. Use groups for shared contexts such as
    /// family subscriptions, trips or house expenses.
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = AuthorizationConstants.GroupsCreatePolicy)]
    public Task<ActionResult<ApiResponse<CreateGroupHandler.Response>>> CreateAsync(
        CreateGroupRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => createGroupHandler.HandleAsync(User.GetRequiredMemberId(), request.Name, request.Description, token),
            cancellationToken,
            StatusCodes.Status201Created);

    /// <summary>
    /// Lists groups visible to the authenticated user.
    /// </summary>
    /// <remarks>
    /// Returns groups where the current user is owner or active member. Results are paginated.
    /// </remarks>
    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.GroupsReadPolicy)]
    public Task<ActionResult<ApiResponse<PagedResult<ListGroupsHandler.Item>>>> ListAsync(
        [FromQuery, Range(1, int.MaxValue)] int pageNumber = 1,
        [FromQuery, Range(1, PageRequest.MaximumPageSize)] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(
            token => listGroupsHandler.HandleAsync(User.GetRequiredMemberId(), new PageRequest(pageNumber, pageSize), token),
            cancellationToken);

    /// <summary>
    /// Gets group details, members and related bills.
    /// </summary>
    /// <remarks>
    /// The current user must belong to the group. Owners also receive ownership flags used by the UI.
    /// </remarks>
    [HttpGet("{groupId:guid}")]
    [Authorize(Policy = AuthorizationConstants.GroupsReadPolicy)]
    public Task<ActionResult<ApiResponse<GetGroupHandler.Response>>> GetAsync(
        Guid groupId,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => getGroupHandler.HandleAsync(User.GetRequiredMemberId(), groupId, token),
            cancellationToken);

    /// <summary>
    /// Adds members to a group by email.
    /// </summary>
    /// <remarks>
    /// Only the group owner can add members. Existing users are linked immediately; unknown emails
    /// are created as pending members and can activate later through Google login.
    /// </remarks>
    [HttpPost("{groupId:guid}/members")]
    [Authorize(Policy = AuthorizationConstants.GroupsManageMembersPolicy)]
    public Task<ActionResult<ApiResponse<AddGroupMembersHandler.Response>>> AddMembersAsync(
        Guid groupId,
        AddGroupMembersRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => addGroupMembersHandler.HandleAsync(User.GetRequiredMemberId(), groupId, request.Emails, token),
            cancellationToken);

    /// <summary>
    /// Removes a member from a group.
    /// </summary>
    /// <remarks>
    /// Only the group owner can remove active members. The relationship is marked removed instead
    /// of hard-deleted so history can remain auditable.
    /// </remarks>
    [HttpDelete("{groupId:guid}/members/{memberId:guid}")]
    [Authorize(Policy = AuthorizationConstants.GroupsManageMembersPolicy)]
    public Task<ActionResult<ApiResponse<bool>>> RemoveMemberAsync(
        Guid groupId,
        Guid memberId,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => removeGroupMemberHandler.HandleAsync(User.GetRequiredMemberId(), groupId, memberId, token),
            cancellationToken);

    /// <summary>
    /// Closes a group.
    /// </summary>
    /// <remarks>
    /// Only the owner can close a group. Closed groups cannot receive new members or be used for new bills.
    /// </remarks>
    [HttpPost("{groupId:guid}/close")]
    [Authorize(Policy = AuthorizationConstants.GroupsDeletePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> CloseAsync(Guid groupId, CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => closeGroupHandler.HandleAsync(User.GetRequiredMemberId(), groupId, token),
            cancellationToken);

    /// <summary>Request body for creating a group.</summary>
    public sealed record CreateGroupRequest(
        [property: Description("Human-readable group name, for example Family Subscriptions.")]
        [Required, MaxLength(150)] string Name,
        [property: Description("Optional note describing what this group is used for.")]
        [MaxLength(500)] string? Description);

    /// <summary>Request body for adding group members.</summary>
    public sealed record AddGroupMembersRequest(
        [property: Description("Email addresses to add to the group.")]
        [Required, MinLength(1)] IReadOnlyCollection<string> Emails);
}
