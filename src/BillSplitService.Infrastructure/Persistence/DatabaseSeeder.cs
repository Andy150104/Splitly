using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private const string SeedAdminEmail = "admin@example.com";
    private static readonly DateTimeOffset SeededAtUtc = new(2026, 8, 7, 0, 0, 0, TimeSpan.Zero);

    public static async Task SeedSampleDataAsync(
        BillSplitDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Members.AnyAsync(member => member.Email == SeedAdminEmail, cancellationToken))
        {
            return;
        }

        var admin = CreateActiveMember("System Administrator", SeedAdminEmail, "seed-google-admin");
        admin.PromoteToAdministrator();

        var members = new[]
        {
            admin,
            CreateActiveMember("Nguyen An", "an@example.com", "seed-google-an"),
            CreateActiveMember("Tran Binh", "binh@example.com", "seed-google-binh"),
            CreateActiveMember("Le Chi", "chi@example.com", "seed-google-chi"),
            CreateActiveMember("Pham Dung", "dung@example.com", "seed-google-dung"),
            CreateActiveMember("Hoang Em", "em@example.com", "seed-google-em")
        };

        var group = new ExpenseGroup(
            "Streaming Subscriptions",
            admin.Id,
            "Sample group for recurring entertainment bills.");
        foreach (var member in members.Skip(1))
        {
            group.AddMember(member.Id);
        }

        var bill = new Bill(
            "YouTube Premium Family",
            250000m,
            "VND",
            admin.Id,
            group.Id,
            DateOnly.FromDateTime(SeededAtUtc.AddDays(7).UtcDateTime),
            "Sample bill split equally between five members.",
            DateOnly.FromDateTime(SeededAtUtc.UtcDateTime));

        foreach (var member in members.Skip(1))
        {
            bill.AddMember(member.Id, member.Email);
        }

        bill.SetSplits(members.Skip(1).Select(member => (member.Id, 50000m)));
        bill.ConfigureVietQrPaymentDestination(
            "970415",
            "VietinBank",
            "113366668888",
            "SYSTEM ADMINISTRATOR");
        bill.Publish(SeededAtUtc);

        var firstPaidSplit = bill.Splits.Single(split => split.MemberId == members[1].Id);
        firstPaidSplit.RecordPayment(
            firstPaidSplit.Amount,
            members[1].Id,
            "Paid by bank transfer",
            paidAtUtc: SeededAtUtc.AddHours(2),
            confirmedByMemberId: admin.Id);

        var secondPartialSplit = bill.Splits.Single(split => split.MemberId == members[2].Id);
        secondPartialSplit.RecordPayment(
            25000m,
            members[2].Id,
            "Partial payment",
            paidAtUtc: SeededAtUtc.AddHours(3),
            confirmedByMemberId: admin.Id);

        bill.RefreshPaymentStatus(SeededAtUtc);

        var sessions = members.Take(3).Select((member, index) => new UserSession(
            member.Id,
            CreateSeedHash($"access-token-{index + 1}"),
            CreateSeedHash($"refresh-token-{index + 1}"),
            SeededAtUtc.AddMinutes(index),
            SeededAtUtc.AddHours(8 + index),
            SeededAtUtc.AddDays(14 + index)));

        var emailJobs = new[]
        {
            CreateSentEmailJob(
                members[1].Email,
                EmailJobType.GroupInvitation,
                nameof(ExpenseGroup),
                group.Id,
                SeededAtUtc.AddMinutes(10)),
            CreateSentEmailJob(
                members[2].Email,
                EmailJobType.BillInvitation,
                nameof(Bill),
                bill.Id,
                SeededAtUtc.AddMinutes(12)),
            new EmailJob(
                members[3].Email,
                EmailJobType.PaymentReminder,
                nameof(BillSplit),
                bill.Splits.Single(split => split.MemberId == members[3].Id).Id,
                SeededAtUtc.AddMinutes(20)),
            CreateFailedEmailJob(
                members[4].Email,
                EmailJobType.PaymentRequest,
                nameof(BillSplit),
                bill.Splits.Single(split => split.MemberId == members[4].Id).Id,
                SeededAtUtc.AddMinutes(25))
        };

        var auditLogs = new[]
        {
            new AuditLog(
                admin.Id,
                "SeedMembersCreated",
                nameof(Member),
                admin.Id,
                SeededAtUtc,
                newValue: "Sample members created",
                traceId: "seed-data"),
            new AuditLog(
                admin.Id,
                "SeedGroupCreated",
                nameof(ExpenseGroup),
                group.Id,
                SeededAtUtc.AddMinutes(1),
                newValue: group.Name,
                traceId: "seed-data"),
            new AuditLog(
                admin.Id,
                "SeedBillPublished",
                nameof(Bill),
                bill.Id,
                SeededAtUtc.AddMinutes(2),
                newValue: bill.Title,
                traceId: "seed-data"),
            new AuditLog(
                admin.Id,
                "SeedPaymentRecorded",
                nameof(Payment),
                firstPaidSplit.Payments.Single().Id,
                SeededAtUtc.AddHours(2),
                newValue: "Paid split sample",
                traceId: "seed-data")
        };

        await dbContext.Members.AddRangeAsync(members, cancellationToken);
        await dbContext.ExpenseGroups.AddAsync(group, cancellationToken);
        await dbContext.Bills.AddAsync(bill, cancellationToken);
        await dbContext.UserSessions.AddRangeAsync(sessions, cancellationToken);
        await dbContext.EmailJobs.AddRangeAsync(emailJobs, cancellationToken);
        await dbContext.AuditLogs.AddRangeAsync(auditLogs, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Member CreateActiveMember(string fullName, string email, string googleSubject)
    {
        var member = new Member(fullName, email);
        member.LinkGoogleIdentity(googleSubject, fullName, null);
        member.Activate(SeededAtUtc);
        return member;
    }

    private static EmailJob CreateSentEmailJob(
        string recipient,
        EmailJobType type,
        string relatedEntityType,
        Guid relatedEntityId,
        DateTimeOffset createdAtUtc)
    {
        var job = new EmailJob(recipient, type, relatedEntityType, relatedEntityId, createdAtUtc);
        job.MarkProcessing();
        job.MarkSent(createdAtUtc.AddMinutes(1));
        return job;
    }

    private static EmailJob CreateFailedEmailJob(
        string recipient,
        EmailJobType type,
        string relatedEntityType,
        Guid relatedEntityId,
        DateTimeOffset createdAtUtc)
    {
        var job = new EmailJob(recipient, type, relatedEntityType, relatedEntityId, createdAtUtc);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            job.MarkFailed("Seeded email delivery failure.", createdAtUtc.AddMinutes(attempt + 1));
        }

        return job;
    }

    private static string CreateSeedHash(string value) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
}
