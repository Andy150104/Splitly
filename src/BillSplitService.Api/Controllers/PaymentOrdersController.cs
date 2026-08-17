using BillSplitService.Api.Authentication;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.PaymentOrders.CreatePaymentOrder;
using BillSplitService.Application.Features.PaymentOrders.GetPaymentOrder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
public sealed class PaymentOrdersController(
    CreatePaymentOrderHandler createHandler,
    GetPaymentOrderHandler getHandler) : AbstractApiAsyncController
{
    [HttpPost("api/bill-splits/{billSplitId:guid}/payment-order")]
    [Authorize(Policy = AuthorizationConstants.PaymentsCreatePolicy)]
    public Task<ActionResult<ApiResponse<CreatePaymentOrderHandler.Response>>> CreatePaymentOrderAsync(
        Guid billSplitId,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => createHandler.HandleAsync(User.GetRequiredMemberId(), billSplitId, token),
            cancellationToken);

    [HttpGet("api/payment-orders/{id:guid}")]
    [Authorize(Policy = AuthorizationConstants.PaymentsReadPolicy)]
    public Task<ActionResult<ApiResponse<GetPaymentOrderHandler.Response>>> GetPaymentOrderAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => getHandler.HandleAsync(User.GetRequiredMemberId(), id, token),
            cancellationToken);
}
