using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Groups.ListGroups;

public sealed class ListGroupsHandler(IExpenseGroupRepository groupRepository)
{
    public async Task<Result<PagedResult<Item>>> HandleAsync(
        Guid actorMemberId,
        PageRequest pageRequest,
        CancellationToken cancellationToken = default)
    {
        var groups = await groupRepository.ListForMemberAsync(actorMemberId, pageRequest, cancellationToken);
        var items = groups.Items.Select(group => new Item(
            group.Id,
            group.Name,
            group.OwnerMemberId == actorMemberId ? GroupMemberRole.Owner.ToString() : GroupMemberRole.Member.ToString(),
            group.Members.Count(member => member.Status != GroupMemberStatus.Removed),
            group.Bills.Count,
            group.Status.ToString(),
            group.UpdatedAtUtc ?? group.CreatedAtUtc)).ToArray();

        return Result<PagedResult<Item>>.Success(
            new PagedResult<Item>(items, groups.TotalCount, groups.PageNumber, groups.PageSize));
    }

    public sealed record Item(
        Guid GroupId,
        string Name,
        string Role,
        int MemberCount,
        int BillCount,
        string Status,
        DateTimeOffset UpdatedAtUtc);
}
