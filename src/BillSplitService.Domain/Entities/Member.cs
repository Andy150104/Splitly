using BillSplitService.Domain.Common;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Domain.Entities;

public sealed class Member : AuditableEntity, IAggregateRoot
{
    private Member()
    {
    }

    public Member(string fullName, string email)
    {
        SetProfile(fullName, email);
    }

    private Member(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Email = email.Trim().ToLowerInvariant();
        FullName = Email.Split('@')[0];
        Status = MemberStatus.Pending;
    }

    public static Member CreatePending(string email) => new(email);

    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? GoogleSubject { get; private set; }
    public string? AvatarUrl { get; private set; }
    public MemberStatus Status { get; private set; } = MemberStatus.Active;
    public MemberRole Role { get; private set; } = MemberRole.User;
    public bool IsActive => Status == MemberStatus.Active;
    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public ICollection<ExpenseGroupMember> GroupMemberships { get; private set; } = [];
    public ICollection<Bill> CreatedBills { get; private set; } = [];
    public ICollection<BillSplit> BillSplits { get; private set; } = [];
    public ICollection<Payment> Payments { get; private set; } = [];

    public void SetProfile(string fullName, string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
    }

    public void Activate(DateTimeOffset authenticatedAtUtc)
    {
        if (Status == MemberStatus.Blocked || Status == MemberStatus.Deleted)
        {
            throw new InvalidOperationException("A blocked or deleted member cannot be activated by login.");
        }

        Status = MemberStatus.Active;
        LastLoginAtUtc = authenticatedAtUtc;
    }

    public void LinkGoogleIdentity(string subject, string? displayName, string? avatarUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        if (GoogleSubject is not null && GoogleSubject != subject)
        {
            throw new InvalidOperationException("The account is already linked to another Google identity.");
        }

        GoogleSubject = subject;
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            FullName = displayName.Trim();
        }

        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? AvatarUrl : avatarUrl.Trim();
    }

    public void Block() => Status = MemberStatus.Blocked;

    public void Unblock()
    {
        if (Status != MemberStatus.Blocked)
        {
            throw new InvalidOperationException("Only a blocked member can be unblocked.");
        }

        Status = MemberStatus.Active;
    }

    public void PromoteToAdministrator() => Role = MemberRole.Administrator;

    public void DemoteToUser() => Role = MemberRole.User;

    public void Deactivate() => Status = MemberStatus.Deleted;
}
