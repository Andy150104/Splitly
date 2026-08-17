using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.VietQr.ListBanks;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/vietqr")]
public sealed class VietQrController(ListVietQrBanksHandler listBanksHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Returns the bank directory currently supported by VietQR.
    /// </summary>
    [HttpGet("banks")]
    [Authorize(Policy = AuthorizationConstants.BanksReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyCollection<VietQrBankInfo>>>> ListBanksAsync(
        CancellationToken cancellationToken) =>
        HandleRequestAsync(token => listBanksHandler.HandleAsync(token), cancellationToken);
}
