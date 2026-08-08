using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class ExpenseGroup : AuditableEntity, IAggregateRoot
{
    private ExpenseGroup()
    {
    }

    public ExpenseGroup(string name, Guid ownerMemberId, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Description = description?.Trim();
        OwnerMemberId = ownerMemberId;
        Members.Add(new ExpenseGroupMember(Id, ownerMemberId, GroupMemberRole.Owner));
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid OwnerMemberId { get; private set; }
    public ExpenseGroupStatus Status { get; private set; } = ExpenseGroupStatus.Active;

    public ICollection<ExpenseGroupMember> Members { get; private set; } = [];
    public ICollection<Bill> Bills { get; private set; } = [];

    public void AddMember(Guid memberId)
    {
        EnsureActive();
        var existing = Members.SingleOrDefault(member => member.MemberId == memberId);
        if (existing is not null)
        {
            throw new InvalidOperationException("The member already belongs to this group.");
        }

        Members.Add(new ExpenseGroupMember(Id, memberId));
    }

    public void RemoveMember(Guid memberId)
    {
        var membership = Members.SingleOrDefault(member =>
            member.MemberId == memberId && member.Status == GroupMemberStatus.Active)
            ?? throw new InvalidOperationException("The member does not belong to this group.");

        membership.Remove();
    }

    public void Close()
    {
        EnsureActive();
        Status = ExpenseGroupStatus.Closed;
    }

    private void EnsureActive()
    {
        if (Status != ExpenseGroupStatus.Active)
        {
            throw new InvalidOperationException("The group is not active.");
        }
    }
}
