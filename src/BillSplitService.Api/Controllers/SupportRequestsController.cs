using System.ComponentModel.DataAnnotations;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.SupportRequests.CreateSupportRequest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Route("api/support-requests")]
public sealed class SupportRequestsController(CreateSupportRequestHandler createSupportRequestHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Submits a support request or payment issue report.
    /// </summary>
    [AllowAnonymous]
    [HttpPost]
    public Task<ActionResult<ApiResponse<Guid>>> CreateAsync(
        CreateSupportRequestInput request,
        CancellationToken cancellationToken)
    {
        Guid? currentMemberId = User.Identity?.IsAuthenticated == true ? User.GetRequiredMemberId() : null;
        return HandleResultAsync(
            token => createSupportRequestHandler.HandleAsync(
                currentMemberId,
                request.ContactEmail,
                request.Type,
                request.BillId,
                request.PaymentOrderId,
                request.Description,
                token),
            cancellationToken);
    }

    public sealed record CreateSupportRequestInput(
        [Required, EmailAddress, MaxLength(320)] string ContactEmail,
        [Required, MaxLength(50)] string Type,
        Guid? BillId,
        Guid? PaymentOrderId,
        [Required, MaxLength(2000)] string Description);
}
