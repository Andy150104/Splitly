using BillSplitService.Domain.Common;
using BillSplitService.Domain.Constants;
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
    public Guid RoleId { get; private set; } = SystemRoles.UserId;
    public AccessRole Role { get; private set; } = null!;
    public bool IsActive => Status == MemberStatus.Active;
    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public ICollection<MemberPermissionOverride> PermissionOverrides { get; private set; } = [];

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

    public void PromoteToAdministrator() => AssignRole(SystemRoles.AdministratorId);

    public void DemoteToUser() => AssignRole(SystemRoles.UserId);

    public void AssignRole(Guid roleId)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role id is required.", nameof(roleId));
        }

        if (RoleId == roleId)
        {
            return;
        }

        RoleId = roleId;
        PermissionOverrides.Clear();
    }

    public void AssignRole(AccessRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        AssignRole(role.Id);
        Role = role;
    }

    public void ReplacePermissionOverrides(IEnumerable<MemberPermissionOverride> overrides)
    {
        PermissionOverrides.Clear();
        foreach (MemberPermissionOverride permissionOverride in overrides)
        {
            PermissionOverrides.Add(permissionOverride);
        }
    }

    public void Deactivate() => Status = MemberStatus.Deleted;
}
