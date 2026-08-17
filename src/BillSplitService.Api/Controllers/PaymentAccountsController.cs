using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.PaymentAccounts.ListPaymentAccounts;
using BillSplitService.Application.Features.PaymentAccounts.SetDefaultPaymentAccount;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/payment-accounts")]
public sealed class PaymentAccountsController(
    ListPaymentAccountsHandler listPaymentAccountsHandler,
    SetDefaultPaymentAccountHandler setDefaultPaymentAccountHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Lists bank accounts connected by the authenticated member.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.PaymentAccountsReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyCollection<ListPaymentAccountsHandler.Item>>>> ListAsync(
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => listPaymentAccountsHandler.HandleAsync(User.GetRequiredMemberId(), token),
            cancellationToken);

    /// <summary>
    /// Makes one connected bank account the default receiving account for future bills.
    /// </summary>
    [HttpPut("{paymentAccountId:guid}/default")]
    [Authorize(Policy = AuthorizationConstants.PaymentAccountsUpdatePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> SetDefaultAsync(
        Guid paymentAccountId,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => setDefaultPaymentAccountHandler.HandleAsync(
                User.GetRequiredMemberId(),
                paymentAccountId,
                token),
            cancellationToken);
}
