using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Groups.GetGroup;

public sealed class GetGroupHandler(IExpenseGroupRepository groupRepository)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        var group = await groupRepository.GetDetailsAsync(groupId, cancellationToken);
        if (group is null || !group.Members.Any(member =>
                member.MemberId == actorMemberId && member.Status != GroupMemberStatus.Removed))
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "GroupNotFound", "Group was not found.");
        }

        var members = group.Members
            .Where(member => member.Status != GroupMemberStatus.Removed)
            .Select(member => new MemberItem(
                member.MemberId,
                member.Member.FullName,
                member.Member.Email,
                member.Role.ToString(),
                member.Member.Status.ToString()))
            .ToArray();
        var bills = group.Bills
            .Where(bill => bill.CreatedByMemberId == actorMemberId || bill.Splits.Any(split => split.MemberId == actorMemberId))
            .Select(bill => new BillItem(bill.Id, bill.Title, bill.TotalAmount, bill.Currency, bill.Status.ToString()))
            .ToArray();

        return Result<Response>.Success(new Response(
            group.Id,
            group.Name,
            group.Description,
            group.Status.ToString(),
            group.OwnerMemberId == actorMemberId,
            members,
            bills));
    }

    public sealed record MemberItem(Guid MemberId, string Name, string Email, string Role, string Status);
    public sealed record BillItem(Guid BillId, string Title, decimal TotalAmount, string Currency, string Status);
    public sealed record Response(
        Guid GroupId,
        string Name,
        string? Description,
        string Status,
        bool IsOwner,
        IReadOnlyCollection<MemberItem> Members,
        IReadOnlyCollection<BillItem> Bills);
}
