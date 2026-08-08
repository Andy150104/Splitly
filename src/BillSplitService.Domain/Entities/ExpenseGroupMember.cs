using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class ExpenseGroupMember
{
    private ExpenseGroupMember()
    {
    }

    public ExpenseGroupMember(
        Guid expenseGroupId,
        Guid memberId,
        GroupMemberRole role = GroupMemberRole.Member)
    {
        ExpenseGroupId = expenseGroupId;
        MemberId = memberId;
        Role = role;
    }

    public Guid ExpenseGroupId { get; private set; }
    public Guid MemberId { get; private set; }
    public DateTimeOffset JoinedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public GroupMemberRole Role { get; private set; }
    public GroupMemberStatus Status { get; private set; } = GroupMemberStatus.Active;

    public ExpenseGroup ExpenseGroup { get; private set; } = null!;
    public Member Member { get; private set; } = null!;

    internal void Remove()
    {
        if (Role == GroupMemberRole.Owner)
        {
            throw new InvalidOperationException("The group owner cannot be removed.");
        }

        Status = GroupMemberStatus.Removed;
    }
}
