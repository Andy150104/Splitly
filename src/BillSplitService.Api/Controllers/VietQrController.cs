using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using BillSplitService.Api.Authorization;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.VietQr.ListBanks;
using BillSplitService.Application.Features.VietQr.LookupAccount;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/vietqr")]
public sealed class VietQrController(
    ListVietQrBanksHandler listBanksHandler,
    LookupVietQrAccountHandler lookupAccountHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Returns the bank directory currently supported by VietQR.
    /// </summary>
    [HttpGet("banks")]
    [Authorize(Policy = AuthorizationConstants.BanksReadPolicy)]
    public Task<ActionResult<ApiResponse<IReadOnlyCollection<VietQrBankInfo>>>> ListBanksAsync(
        CancellationToken cancellationToken) =>
        HandleRequestAsync(token => listBanksHandler.HandleAsync(token), cancellationToken);

    /// <summary>
    /// Verifies a VietQR-supported bank account and returns its account-holder name.
    /// </summary>
    /// <remarks>
    /// Call after selecting a bank and entering a 6-19 digit account number. The returned name
    /// is provider-verified. Do not accept a manually edited name when lookup is supported.
    /// </remarks>
    [HttpPost("account-lookup")]
    [Authorize(Policy = AuthorizationConstants.PayoutAccountsCreatePolicy)]
    [EnableRateLimiting("vietqr-account-lookup")]
    public Task<ActionResult<ApiResponse<LookupVietQrAccountHandler.Response>>> LookupAccountAsync(
        [FromBody] LookupAccountRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => lookupAccountHandler.HandleAsync(request.BankBin, request.AccountNumber, token),
            cancellationToken);

    public sealed record LookupAccountRequest(
        [property: Description("Six-digit VietQR/NAPAS bank BIN from GET /api/vietqr/banks.")]
        [Required, RegularExpression("^[0-9]{6}$")]
        string BankBin,
        [property: Description("Beneficiary account number containing 6 to 19 digits.")]
        [Required, RegularExpression("^[0-9]{6,19}$")]
        string AccountNumber);
}
