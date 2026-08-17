using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.PayoutAccounts.AddPayoutAccount;
using BillSplitService.Application.Features.PayoutAccounts.ListPayoutAccounts;
using BillSplitService.Application.Features.PayoutAccounts.SetDefaultPayoutAccount;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/payout-accounts")]
public sealed class PayoutAccountsController(
    AddPayoutAccountHandler addHandler,
    ListPayoutAccountsHandler listHandler,
    SetDefaultPayoutAccountHandler setDefaultHandler) : AbstractApiAsyncController
{
    [HttpPost]
    [Authorize(Policy = AuthorizationConstants.PayoutAccountsCreatePolicy)]
    public Task<ActionResult<ApiResponse<AddPayoutAccountHandler.Response>>> AddAsync(
        [FromBody] AddPayoutAccountHandler.Request request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => addHandler.HandleAsync(User.GetRequiredMemberId(), request, token),
            cancellationToken);

    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.PayoutAccountsReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyCollection<ListPayoutAccountsHandler.Item>>>> ListAsync(
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => listHandler.HandleAsync(User.GetRequiredMemberId(), token),
            cancellationToken);

    [HttpPut("{id:guid}/default")]
    [Authorize(Policy = AuthorizationConstants.PayoutAccountsUpdatePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> SetDefaultAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => setDefaultHandler.HandleAsync(User.GetRequiredMemberId(), id, token),
            cancellationToken);
}
