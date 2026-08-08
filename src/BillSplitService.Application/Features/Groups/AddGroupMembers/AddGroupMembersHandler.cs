using System.Net.Mail;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Groups.AddGroupMembers;

public sealed class AddGroupMembersHandler(
    IExpenseGroupRepository groupRepository,
    IMemberRepository memberRepository,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid groupId,
        IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken = default)
    {
        ExpenseGroup? group = await groupRepository.GetWithMembersByIdAsync(groupId, cancellationToken);
        if (group is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "GroupNotFound", "Group was not found.");
        }

        if (group.OwnerMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "GroupOwnerRequired", "Only the group owner can add members.");
        }

        string[] normalizedEmails;
        try
        {
            normalizedEmails = emails.Select(NormalizeEmail).Distinct().ToArray();
        }
        catch (FormatException)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidEmail", "One or more emails are invalid.");
        }

        if (normalizedEmails.Length == 0)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "MembersRequired", "At least one email is required.");
        }

        var membersByEmail = (await memberRepository.GetByEmailsAsync(normalizedEmails, cancellationToken))
            .ToDictionary(member => member.Email);
        int createdAccounts = 0;
        DateTimeOffset now = clock.UtcNow;

        foreach (string email in normalizedEmails)
        {
            if (!membersByEmail.TryGetValue(email, out Member? member))
            {
                member = Member.CreatePending(email);
                await memberRepository.AddAsync(member, cancellationToken);
                membersByEmail[email] = member;
                createdAccounts++;
            }

            if (group.Members.Any(item => item.MemberId == member.Id && item.Status != GroupMemberStatus.Removed))
            {
                return Result<Response>.Failure(ResultErrorType.Conflict, "GroupMemberExists", $"{email} already belongs to the group.");
            }

            group.AddMember(member.Id);
            if (member.Status == MemberStatus.Pending)
            {
                await emailJobRepository.AddAsync(
                    new EmailJob(email, EmailJobType.GroupInvitation, nameof(ExpenseGroup), group.Id, now),
                    cancellationToken);
            }
        }

        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "GroupMembersAdded", nameof(ExpenseGroup), group.Id, now, newValue: string.Join(',', normalizedEmails)),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(normalizedEmails.Length, createdAccounts));
    }

    private static string NormalizeEmail(string email)
    {
        var address = new MailAddress(email.Trim());
        return address.Address.ToLowerInvariant();
    }

    public sealed record Response(int AddedCount, int PendingAccountCount);
}
