using BillSplitService.Application.Features.Admin.ApprovePayout;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Admin.ListReviewRequiredPayouts;
using BillSplitService.Application.Features.Admin.ManualResolvePayout;
using BillSplitService.Application.Features.Admin.RetryPayout;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize]
[Route("api/admin/payouts")]
public sealed class AdminPayoutsController(
    ListReviewRequiredPayoutsHandler listHandler,
    RetryPayoutHandler retryHandler,
    ManualResolvePayoutHandler manualResolveHandler,
    ApprovePayoutHandler approveHandler) : AbstractApiAsyncController
{
    [HttpGet("review-required")]
    [Authorize(Policy = AuthorizationConstants.PayoutsReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyCollection<ListReviewRequiredPayoutsHandler.Item>>>> ListReviewRequiredAsync(
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            listHandler.HandleAsync,
            cancellationToken);

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = AuthorizationConstants.PayoutsResolvePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> ApproveAsync(Guid id, CancellationToken cancellationToken) =>
        HandleResultAsync(token => approveHandler.HandleAsync(User.GetRequiredMemberId(), id, token), cancellationToken);

    [HttpPost("{id:guid}/retry")]
    [Authorize(Policy = AuthorizationConstants.PayoutsRetryPolicy)]
    public Task<ActionResult<ApiResponse<bool>>> RetryAsync(
        Guid id,
        [FromBody] RetryPayoutHandler.Request? request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => retryHandler.HandleAsync(id, request, token),
            cancellationToken);

    [HttpPost("{id:guid}/manual-resolve")]
    [Authorize(Policy = AuthorizationConstants.PayoutsResolvePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> ManualResolveAsync(
        Guid id,
        [FromBody] ManualResolvePayoutHandler.Request request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => manualResolveHandler.HandleAsync(User.GetRequiredMemberId(), id, request, token),
            cancellationToken);
}
