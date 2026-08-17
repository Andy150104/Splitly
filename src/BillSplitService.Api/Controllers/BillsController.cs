using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using BillSplitService.Api.Authentication;
using BillSplitService.Api.Responses;
using BillSplitService.Application.Features.Bills.AddBillMembers;
using BillSplitService.Application.Features.Bills.CalculateBill;
using BillSplitService.Application.Features.Bills.ConfigureVietQrPayment;
using BillSplitService.Application.Features.Bills.CancelBill;
using BillSplitService.Application.Features.Bills.CreateBill;
using BillSplitService.Application.Features.Bills.GetBill;
using BillSplitService.Application.Features.Bills.ListBills;
using BillSplitService.Application.Features.Bills.PublishBill;
using BillSplitService.Application.Features.Bills.RemoveBillMember;
using BillSplitService.Application.Features.Bills.SendBillReminders;
using BillSplitService.Application.Features.Bills.UpdateBill;
using BillSplitService.Application.Features.Payments.RecordManualPayment;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BillSplitService.Api.Authorization;

namespace BillSplitService.Api.Controllers;

[Authorize(Policy = AuthorizationConstants.AuthenticatedUserPolicy)]
[Route("api/bills")]
public sealed class BillsController(
    CreateBillHandler createBillHandler,
    UpdateBillHandler updateBillHandler,
    AddBillMembersHandler addBillMembersHandler,
    RemoveBillMemberHandler removeBillMemberHandler,
    CalculateBillHandler calculateBillHandler,
    ConfigureVietQrPaymentHandler configureVietQrPaymentHandler,
    PublishBillHandler publishBillHandler,
    ListBillsHandler listBillsHandler,
    GetBillHandler getBillHandler,
    CancelBillHandler cancelBillHandler,
    SendBillRemindersHandler sendBillRemindersHandler,
    RecordManualPaymentHandler recordManualPaymentHandler) : AbstractApiAsyncController
{
    /// <summary>
    /// Creates a draft bill.
    /// </summary>
    /// <remarks>
    /// Creates the bill header only. Add members and calculate splits before publishing.
    /// The authenticated user becomes the bill owner.
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = AuthorizationConstants.BillsCreatePolicy)]
    public Task<ActionResult<ApiResponse<CreateBillHandler.Response>>> CreateAsync(
        SaveBillRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => createBillHandler.HandleAsync(
                User.GetRequiredMemberId(), request.Title, request.TotalAmount, request.Currency,
                request.GroupId, request.BillDate, request.DueDate, request.Description, token),
            cancellationToken,
            StatusCodes.Status201Created);

    /// <summary>
    /// Updates a draft bill.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can update a bill, and only while it is still in Draft status.
    /// </remarks>
    [HttpPut("{billId:guid}")]
    [Authorize(Policy = AuthorizationConstants.BillsUpdatePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> UpdateAsync(
        Guid billId,
        SaveBillRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => updateBillHandler.HandleAsync(
                User.GetRequiredMemberId(), billId, request.Title, request.TotalAmount, request.Currency,
                request.GroupId, request.BillDate, request.DueDate, request.Description, token),
            cancellationToken);

    /// <summary>
    /// Lists bills for the authenticated user.
    /// </summary>
    /// <remarks>
    /// By default returns bills owned by the current user. Set owed=true to list bills where
    /// the current user is one of the members who owes money.
    /// </remarks>
    [HttpGet]
    [Authorize(Policy = AuthorizationConstants.BillsReadPolicy)]
    public Task<ActionResult<ApiResponse<PagedResult<ListBillsHandler.Item>>>> ListAsync(
        [FromQuery] bool owed = false,
        [FromQuery, Range(1, int.MaxValue)] int pageNumber = 1,
        [FromQuery, Range(1, PageRequest.MaximumPageSize)] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        HandleResultAsync(
            token => listBillsHandler.HandleAsync(User.GetRequiredMemberId(), owed, new PageRequest(pageNumber, pageSize), token),
            cancellationToken);

    /// <summary>
    /// Gets a bill with split and payment status.
    /// </summary>
    /// <remarks>
    /// The current user must be the bill owner or one of the bill members.
    /// </remarks>
    [HttpGet("{billId:guid}")]
    [Authorize(Policy = AuthorizationConstants.BillsReadPolicy)]
    public Task<ActionResult<ApiResponse<GetBillHandler.Response>>> GetAsync(Guid billId, CancellationToken cancellationToken) =>
        HandleResultAsync(token => getBillHandler.HandleAsync(User.GetRequiredMemberId(), billId, token), cancellationToken);

    /// <summary>
    /// Adds members to a draft bill.
    /// </summary>
    /// <remarks>
    /// The bill owner can add members by email, by group member ID, or include themselves.
    /// Splits should be recalculated after changing members.
    /// </remarks>
    [HttpPost("{billId:guid}/members")]
    [Authorize(Policy = AuthorizationConstants.BillsManageMembersPolicy)]
    public Task<ActionResult<ApiResponse<AddBillMembersHandler.Response>>> AddMembersAsync(
        Guid billId,
        AddBillMembersRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => addBillMembersHandler.HandleAsync(
                User.GetRequiredMemberId(), billId, request.Emails ?? [], request.GroupMemberIds ?? [], request.IncludeOwner, token),
            cancellationToken);

    /// <summary>
    /// Removes a member from a draft bill.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can remove members. Removing a member requires recalculating splits.
    /// </remarks>
    [HttpDelete("{billId:guid}/members/{memberId:guid}")]
    [Authorize(Policy = AuthorizationConstants.BillsManageMembersPolicy)]
    public Task<ActionResult<ApiResponse<bool>>> RemoveMemberAsync(Guid billId, Guid memberId, CancellationToken cancellationToken) =>
        HandleResultAsync(token => removeBillMemberHandler.HandleAsync(User.GetRequiredMemberId(), billId, memberId, token), cancellationToken);

    /// <summary>
    /// Calculates split amounts for a draft bill.
    /// </summary>
    /// <remarks>
    /// Use Equal to split the total evenly across bill members, or Custom to submit exact member amounts.
    /// The sum of custom allocations must equal the bill total.
    /// </remarks>
    [HttpPost("{billId:guid}/calculate")]
    [Authorize(Policy = AuthorizationConstants.BillsCalculatePolicy)]
    public Task<ActionResult<ApiResponse<CalculateBillHandler.Response>>> CalculateAsync(
        Guid billId,
        CalculateBillRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => calculateBillHandler.HandleAsync(
                User.GetRequiredMemberId(), billId, request.Method,
                request.Allocations?.Select(item => new CalculateBillHandler.CustomAllocation(item.MemberId, item.Amount)).ToArray() ?? [], token),
            cancellationToken);

    /// <summary>
    /// Configures the bank account that will receive VietQR payments for this bill.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can configure it, and only while the bill is Draft.
    /// Each member will receive a VietQR containing their own remaining split amount.
    /// </remarks>
    [HttpPut("{billId:guid}/vietqr-payment")]
    [Authorize(Policy = AuthorizationConstants.BillsConfigurePaymentPolicy)]
    public Task<ActionResult<ApiResponse<ConfigureVietQrPaymentHandler.Response>>> ConfigureVietQrPaymentAsync(
        Guid billId,
        ConfigureVietQrPaymentRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => configureVietQrPaymentHandler.HandleAsync(
                User.GetRequiredMemberId(),
                billId,
                request.BankBin,
                request.BankName,
                request.AccountNumber,
                request.AccountName,
                token),
            cancellationToken);

    /// <summary>
    /// Publishes a bill and starts payment tracking.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can publish. The bill must have members and calculated split amounts
    /// whose total equals the bill total.
    /// </remarks>
    [HttpPost("{billId:guid}/publish")]
    [Authorize(Policy = AuthorizationConstants.BillsPublishPolicy)]
    public Task<ActionResult<ApiResponse<PublishBillHandler.Response>>> PublishAsync(
        Guid billId,
        [FromBody] PublishBillHandler.Request? request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(token => publishBillHandler.HandleAsync(User.GetRequiredMemberId(), billId, request, token), cancellationToken);

    /// <summary>
    /// Cancels an unpaid bill.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can cancel. Bills with recorded payments cannot be cancelled through
    /// this endpoint because they need adjustment or refund handling.
    /// </remarks>
    [HttpPost("{billId:guid}/cancel")]
    [Authorize(Policy = AuthorizationConstants.BillsDeletePolicy)]
    public Task<ActionResult<ApiResponse<bool>>> CancelAsync(Guid billId, CancelBillRequest request, CancellationToken cancellationToken) =>
        HandleResultAsync(token => cancelBillHandler.HandleAsync(User.GetRequiredMemberId(), billId, request.Reason, token), cancellationToken);

    /// <summary>
    /// Queues payment reminder emails.
    /// </summary>
    /// <remarks>
    /// Only the bill owner can request reminders. Submit memberIds to target specific members,
    /// or omit memberIds to remind all members with outstanding amounts.
    /// </remarks>
    [HttpPost("{billId:guid}/reminders")]
    [Authorize(Policy = AuthorizationConstants.BillsSendRemindersPolicy)]
    public Task<ActionResult<ApiResponse<SendBillRemindersHandler.Response>>> RemindAsync(
        Guid billId,
        SendRemindersRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(token => sendBillRemindersHandler.HandleAsync(User.GetRequiredMemberId(), billId, request.MemberIds ?? [], token), cancellationToken);

    /// <summary>
    /// Records a manual payment for a bill member.
    /// </summary>
    /// <remarks>
    /// The bill owner confirms that a member paid outside the system, for example by cash or bank transfer.
    /// The amount cannot exceed the member's outstanding split amount.
    /// </remarks>
    [HttpPost("{billId:guid}/members/{memberId:guid}/manual-payments")]
    [Authorize(Policy = AuthorizationConstants.PaymentsRecordManualPolicy)]
    public Task<ActionResult<ApiResponse<RecordManualPaymentHandler.Response>>> RecordManualPaymentAsync(
        Guid billId,
        Guid memberId,
        ManualPaymentRequest request,
        CancellationToken cancellationToken) =>
        HandleResultAsync(
            token => recordManualPaymentHandler.HandleAsync(
                User.GetRequiredMemberId(), billId, memberId, request.Amount, request.Method,
                request.PaidAtUtc, request.Note, token),
            cancellationToken,
            StatusCodes.Status201Created);

    /// <summary>Request body for creating or updating a bill.</summary>
    public sealed record SaveBillRequest(
        [property: Description("Bill title, for example YouTube Premium Family.")]
        [Required, MaxLength(200)] string Title,
        [property: Description("Total amount paid by the bill owner before splitting.")]
        [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true)] decimal TotalAmount,
        [property: Description("ISO currency code. Use VND, USD, etc.")]
        [Required, StringLength(3, MinimumLength = 3)] string Currency = "VND",
        [property: Description("Optional group ID when this bill belongs to a group.")]
        Guid? GroupId = null,
        [property: Description("Date shown on the original bill or invoice.")]
        DateOnly? BillDate = null,
        [property: Description("Date members should pay before.")]
        DateOnly? DueDate = null,
        [property: Description("Optional note or context for the bill.")]
        [MaxLength(1000)] string? Description = null);

    /// <summary>Request body for adding bill members.</summary>
    public sealed record AddBillMembersRequest(
        [property: Description("Emails to add directly to the bill.")]
        IReadOnlyCollection<string>? Emails,
        [property: Description("Existing group member IDs to add when the bill belongs to a group.")]
        IReadOnlyCollection<Guid>? GroupMemberIds,
        [property: Description("True adds the bill owner as one of the members who shares the cost.")]
        bool IncludeOwner = false);

    /// <summary>Request body for calculating bill splits.</summary>
    public sealed record CalculateBillRequest(
        [property: Description("Split method. Use Equal for automatic equal split, Custom for exact allocations.")]
        BillSplitMethod Method,
        [property: Description("Required for Custom split. Each member must appear once and total must equal the bill total.")]
        IReadOnlyCollection<CustomAllocationRequest>? Allocations);

    /// <summary>One custom split amount for a bill member.</summary>
    public sealed record CustomAllocationRequest(
        [property: Description("Bill member ID receiving this split amount.")]
        Guid MemberId,
        [property: Description("Amount this member must pay.")]
        decimal Amount);

    /// <summary>Request body for configuring the VietQR payment destination.</summary>
    public sealed record ConfigureVietQrPaymentRequest(
        [property: Description("Six-digit bank BIN returned by GET /api/vietqr/banks.")]
        [Required, RegularExpression("^[0-9]{6}$")] string BankBin,
        [property: Description("Bank display name/short name selected by the owner.")]
        [Required, MaxLength(150)] string BankName,
        [property: Description("Destination bank account number or supported alias.")]
        [Required, StringLength(19, MinimumLength = 3), RegularExpression("^[A-Za-z0-9]+$")] string AccountNumber,
        [property: Description("Beneficiary name displayed next to the VietQR image.")]
        [Required, MaxLength(100)] string AccountName);

    /// <summary>Request body for cancelling a bill.</summary>
    public sealed record CancelBillRequest(
        [property: Description("Reason recorded in the audit log and returned to users.")]
        [Required, MaxLength(500)] string Reason);

    /// <summary>Request body for sending reminders.</summary>
    public sealed record SendRemindersRequest(
        [property: Description("Optional member IDs to remind. Leave empty to remind all unpaid members.")]
        IReadOnlyCollection<Guid>? MemberIds);

    /// <summary>Request body for recording a manual payment.</summary>
    public sealed record ManualPaymentRequest(
        [property: Description("Amount paid by the member.")]
        [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true)] decimal Amount,
        [property: Description("Payment method label, for example Cash, BankTransfer or Momo.")]
        [Required, MaxLength(50)] string Method,
        [property: Description("When the payment happened. Leave empty to use current UTC time.")]
        DateTimeOffset? PaidAtUtc,
        [property: Description("Optional note from the bill owner.")]
        [MaxLength(500)] string? Note);
}
