using System.Net.Mail;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Bills.AddBillMembers;

public sealed class AddBillMembersHandler(
    IBillRepository billRepository,
    IExpenseGroupRepository groupRepository,
    IMemberRepository memberRepository,
    IBillSplitCalculator splitCalculator,
    IRepository<EmailJob> emailJobRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Response>> HandleAsync(
        Guid actorMemberId,
        Guid billId,
        IReadOnlyCollection<string> emails,
        IReadOnlyCollection<Guid> groupMemberIds,
        bool includeOwner,
        CancellationToken cancellationToken = default)
    {
        Bill? bill = await billRepository.GetWithSplitsByIdAsync(billId, cancellationToken);
        if (bill is null)
        {
            return Result<Response>.Failure(ResultErrorType.NotFound, "BillNotFound", "Bill was not found.");
        }

        if (bill.CreatedByMemberId != actorMemberId)
        {
            return Result<Response>.Failure(ResultErrorType.Forbidden, "BillOwnerRequired", "Only the bill owner can add members.");
        }

        var selectedMembers = new Dictionary<Guid, Member>();
        string[] normalizedEmails;
        try
        {
            normalizedEmails = emails.Select(NormalizeEmail).Distinct().ToArray();
        }
        catch (FormatException)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "InvalidEmail", "One or more emails are invalid.");
        }

        foreach (Member member in await memberRepository.GetByEmailsAsync(normalizedEmails, cancellationToken))
        {
            selectedMembers[member.Id] = member;
        }

        foreach (string email in normalizedEmails.Where(email => selectedMembers.Values.All(member => member.Email != email)))
        {
            var member = Member.CreatePending(email);
            await memberRepository.AddAsync(member, cancellationToken);
            selectedMembers[member.Id] = member;
        }

        if (groupMemberIds.Count > 0)
        {
            if (!bill.ExpenseGroupId.HasValue)
            {
                return Result<Response>.Failure(ResultErrorType.Validation, "BillGroupRequired", "The bill is not associated with a group.");
            }

            ExpenseGroup? group = await groupRepository.GetDetailsAsync(bill.ExpenseGroupId.Value, cancellationToken);
            var allowedIds = group?.Members
                .Where(member => member.Status != GroupMemberStatus.Removed)
                .Select(member => member.MemberId)
                .ToHashSet() ?? [];
            if (groupMemberIds.Any(memberId => !allowedIds.Contains(memberId)))
            {
                return Result<Response>.Failure(ResultErrorType.Validation, "InvalidGroupMember", "One or more selected members are unavailable.");
            }

            foreach (Member member in await memberRepository.GetByIdsAsync(groupMemberIds, cancellationToken))
            {
                selectedMembers[member.Id] = member;
            }
        }

        if (includeOwner)
        {
            Member? owner = await memberRepository.GetByIdForUpdateAsync(actorMemberId, cancellationToken);
            if (owner is not null)
            {
                selectedMembers[owner.Id] = owner;
            }
        }

        if (selectedMembers.Count == 0)
        {
            return Result<Response>.Failure(ResultErrorType.Validation, "BillMembersRequired", "At least one member is required.");
        }

        DateTimeOffset now = clock.UtcNow;
        try
        {
            foreach (Member member in selectedMembers.Values)
            {
                bill.AddMember(member.Id, member.Email);
                if (member.Status == MemberStatus.Pending)
                {
                    await emailJobRepository.AddAsync(new EmailJob(member.Email, EmailJobType.BillInvitation, nameof(Bill), bill.Id, now), cancellationToken);
                }
            }
        }
        catch (InvalidOperationException exception)
        {
            return Result<Response>.Failure(ResultErrorType.Conflict, "BillMemberExists", exception.Message);
        }

        if (bill.SplitMethod == BillSplitMethod.Equal)
        {
            var allocations = splitCalculator
                .SplitEqually(bill.TotalAmount, bill.Splits.Select(split => split.MemberId).Order().ToArray(), bill.Currency)
                .Select(item => (item.MemberId, item.Amount));
            bill.SetSplits(allocations, BillSplitMethod.Equal);
        }

        await auditRepository.AddAsync(new AuditLog(actorMemberId, "BillMembersAdded", nameof(Bill), bill.Id, now, newValue: string.Join(',', selectedMembers.Keys)), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<Response>.Success(new Response(selectedMembers.Count));
    }

    private static string NormalizeEmail(string email) => new MailAddress(email.Trim()).Address.ToLowerInvariant();

    public sealed record Response(int AddedCount);
}
