using BillSplitService.Domain.Common;
using BillSplitService.Domain.Entities;
using BillSplitService.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace BillSplitService.Infrastructure.Persistence;

public sealed class BillSplitDbContext(
    DbContextOptions<BillSplitDbContext> options,
    IRequestContext requestContext)
    : DbContext(options)
{
    public DbSet<Config> Configs => Set<Config>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<AccessRole> AccessRoles => Set<AccessRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<MemberPermissionOverride> MemberPermissionOverrides => Set<MemberPermissionOverride>();
    public DbSet<ExpenseGroup> ExpenseGroups => Set<ExpenseGroup>();
    public DbSet<ExpenseGroupMember> ExpenseGroupMembers => Set<ExpenseGroupMember>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillSplit> BillSplits => Set<BillSplit>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<MemberPaymentAccount> MemberPaymentAccounts => Set<MemberPaymentAccount>();
    public DbSet<BeneficiaryPayoutAccount> BeneficiaryPayoutAccounts => Set<BeneficiaryPayoutAccount>();
    public DbSet<PaymentOrder> PaymentOrders => Set<PaymentOrder>();
    public DbSet<Payout> Payouts => Set<Payout>();
    public DbSet<WebhookInbox> WebhookInbox => Set<WebhookInbox>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<EmailJob> EmailJobs => Set<EmailJob>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();
    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillSplitDbContext).Assembly);

        // Every domain entity receives its Guid in BaseEntity. Tell EF Core that
        // these keys are client-generated; otherwise a new dependent added to a
        // tracked aggregate (BillSplit, Payment, GroupMember, ...) can be treated
        // as an existing row and EF emits UPDATE instead of INSERT.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(type => typeof(BaseEntity).IsAssignableFrom(type.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(BaseEntity.Id))
                .ValueGeneratedNever();
        }

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.MarkUpdated(now);
            }
        }

        foreach (var entry in ChangeTracker.Entries<AuditLog>().Where(entry => entry.State == EntityState.Added))
        {
            entry.Entity.AttachRequestContext(requestContext.TraceId, requestContext.IpAddress, requestContext.UserAgent);
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
