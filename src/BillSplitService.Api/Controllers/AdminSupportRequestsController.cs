using System.ComponentModel.DataAnnotations;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Admin.GetSupportRequests;
using BillSplitService.Application.Features.Admin.UpdateSupportRequestStatus;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize]
[Route("api/admin/support-requests")]
public sealed class AdminSupportRequestsController(
    GetSupportRequestsHandler getSupportRequestsHandler,
    UpdateSupportRequestStatusHandler updateSupportRequestStatusHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Lists all support requests and payment issue reports for Admin.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.SupportRequestsReadPolicy)]
    public Task<ActionResult<ApiResponse<PagedResult<SupportRequestDto>>>> ListAsync(
        [FromQuery] string? status = null,
        [FromQuery] string? type = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(
            token => getSupportRequestsHandler.HandleAsync(status, type, page, pageSize, token),
            cancellationToken);

    /// <summary>
    /// Updates support request status (InReview, Resolved, Dismissed) and resolution notes.
    /// </summary>
    [HttpPatch("{requestId:guid}/status")]
    [Authorize(Policy = AuthorizationConstants.SupportRequestsUpdatePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> UpdateStatusAsync(
        Guid requestId,
        UpdateSupportRequestStatusInput request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => updateSupportRequestStatusHandler.HandleAsync(
                requestId,
                request.Status,
                request.ResolutionNote,
                User.GetRequiredMemberId(),
                token),
            cancellationToken);

    public sealed record UpdateSupportRequestStatusInput(
        [Required, MaxLength(50)] string Status,
        [MaxLength(2000)] string? ResolutionNote);
}
