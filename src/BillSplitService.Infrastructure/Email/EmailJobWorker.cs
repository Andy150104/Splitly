using System.Net;
using System.Net.Mail;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;
using BillSplitService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BillSplitService.Infrastructure.Email;

internal sealed class EmailJobWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<EmailJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]) ||
            string.IsNullOrWhiteSpace(configuration["Email:From"]))
        {
            logger.LogInformation("Email job worker is disabled because SMTP is not configured.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessNextAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Email worker iteration failed.");
            }
        }
    }

    private async Task ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BillSplitDbContext>();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        EmailJob? job = await dbContext.EmailJobs
            .Where(item => item.Status == EmailJobStatus.Pending &&
                (item.NextAttemptAtUtc == null || item.NextAttemptAtUtc <= now))
            .OrderBy(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (job is null)
        {
            return;
        }

        job.MarkProcessing();
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            (string subject, string body) = await BuildMessageAsync(dbContext, job, cancellationToken);
            await SendAsync(job.Recipient, subject, body, cancellationToken);
            job.MarkSent(DateTimeOffset.UtcNow);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            job.MarkFailed(exception.GetType().Name, DateTimeOffset.UtcNow);
            logger.LogWarning("Email job {EmailJobId} failed with {FailureType}.", job.Id, exception.GetType().Name);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<(string Subject, string Body)> BuildMessageAsync(
        BillSplitDbContext dbContext,
        EmailJob job,
        CancellationToken cancellationToken)
    {
        string baseUrl = configuration["PublicBaseUrl"]?.TrimEnd('/') ?? "https://localhost";
        if (job.RelatedEntityType == nameof(Bill))
        {
            Bill? bill = await dbContext.Bills.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (bill is null)
            {
                throw new InvalidOperationException("Related bill was not found.");
            }

            return ($"Bill Split: {bill.Title}", $"You have an update for {bill.Title}. View it at {baseUrl}/bills/{bill.Id}.");
        }

        if (job.RelatedEntityType == nameof(ExpenseGroup))
        {
            ExpenseGroup? group = await dbContext.ExpenseGroups.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (group is null)
            {
                throw new InvalidOperationException("Related group was not found.");
            }

            return ($"Invitation to {group.Name}", $"You were invited to {group.Name}. Sign in at {baseUrl}/login.");
        }

        if (job.RelatedEntityType == nameof(Payment))
        {
            Payment? payment = await dbContext.Payments
                .AsNoTracking()
                .Include(item => item.BillSplit)
                .ThenInclude(split => split.Bill)
                .SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (payment is null)
            {
                throw new InvalidOperationException("Related payment was not found.");
            }

            return ("Payment confirmed", $"Payment {payment.Id} for {payment.Amount} was confirmed for {payment.BillSplit.Bill.Title}.");
        }

        throw new InvalidOperationException("Email job entity type is unsupported.");
    }

    private async Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        string? host = configuration["Email:Smtp:Host"];
        string? from = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            throw new InvalidOperationException("SMTP email delivery is not configured.");
        }

        int port = int.TryParse(configuration["Email:Smtp:Port"], out int configuredPort) ? configuredPort : 587;
        bool enableSsl = !bool.TryParse(configuration["Email:Smtp:EnableSsl"], out bool configuredSsl) || configuredSsl;
        string? username = configuration["Email:Smtp:Username"];
        string? password = configuration["Email:Smtp:Password"];
        using var message = new MailMessage(from, recipient) { Subject = subject, Body = body };
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            Credentials = string.IsNullOrWhiteSpace(username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(username, password)
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
