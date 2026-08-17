using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Admin.GetSupportRequests;

public sealed class GetSupportRequestsHandler(IReadRepository<SupportRequest> supportRequestRepository)
{
    public async Task<Result<PagedResult<SupportRequestDto>>> HandleAsync(
        string? statusFilter,
        string? typeFilter,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        SupportRequestStatus? status = Enum.TryParse<SupportRequestStatus>(statusFilter, ignoreCase: true, out var s) ? s : null;
        SupportRequestType? type = Enum.TryParse<SupportRequestType>(typeFilter, ignoreCase: true, out var t) ? t : null;

        var specification = new SupportRequestsSpecification(status, type);
        PagedResult<SupportRequest> pageResult = await supportRequestRepository.ListPageAsync(
            specification,
            new PageRequest(page, pageSize),
            cancellationToken);

        var dtos = pageResult.Items.Select(r => new SupportRequestDto(
            r.Id,
            r.MemberId,
            r.Member?.FullName,
            r.ContactEmail,
            r.Type.ToString(),
            r.BillId,
            r.Bill?.Title,
            r.PaymentOrderId,
            r.Description,
            r.Status.ToString(),
            r.ResolutionNote,
            r.ResolvedByMemberId,
            r.ResolvedByMember?.FullName,
            r.CreatedAtUtc,
            r.ResolvedAtUtc)).ToList();

        return Result<PagedResult<SupportRequestDto>>.Success(
            new PagedResult<SupportRequestDto>(dtos, pageResult.TotalCount, pageResult.PageNumber, pageResult.PageSize));
    }

    private sealed class SupportRequestsSpecification : Specification<SupportRequest>
    {
        public SupportRequestsSpecification(SupportRequestStatus? status, SupportRequestType? type)
            : base(r => (!status.HasValue || r.Status == status.Value) && (!type.HasValue || r.Type == type.Value))
        {
            AddInclude(r => r.Member!);
            AddInclude(r => r.Bill!);
            AddInclude(r => r.PaymentOrder!);
            AddInclude(r => r.ResolvedByMember!);
            ApplyOrderByDescending(r => r.CreatedAtUtc);
        }
    }
}

public sealed record SupportRequestDto(
    Guid Id,
    Guid? MemberId,
    string? MemberName,
    string ContactEmail,
    string Type,
    Guid? BillId,
    string? BillTitle,
    Guid? PaymentOrderId,
    string Description,
    string Status,
    string? ResolutionNote,
    Guid? ResolvedByMemberId,
    string? ResolvedByMemberName,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ResolvedAtUtc);
