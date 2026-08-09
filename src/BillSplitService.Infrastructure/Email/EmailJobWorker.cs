using System.Globalization;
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
            EmailMessage content = await BuildMessageAsync(dbContext, job, cancellationToken);
            await SendAsync(job.Recipient, content.Subject, content.Body, content.IsHtml, cancellationToken);
            job.MarkSent(DateTimeOffset.UtcNow);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            job.MarkFailed(exception.GetType().Name, DateTimeOffset.UtcNow);
            logger.LogWarning(exception, "Email job {EmailJobId} failed.", job.Id);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<EmailMessage> BuildMessageAsync(
        BillSplitDbContext dbContext,
        EmailJob job,
        CancellationToken cancellationToken)
    {
        string baseUrl = configuration["PublicBaseUrl"]?.TrimEnd('/') ?? "https://localhost";

        if (job.RelatedEntityType == nameof(BillSplit))
        {
            BillSplit? split = await dbContext.BillSplits
                .AsNoTracking()
                .Include(item => item.Bill)
                .Include(item => item.Member)
                .SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (split is null)
            {
                throw new InvalidOperationException("Related bill split was not found.");
            }

            Bill bill = split.Bill;
            if (split.RemainingAmount <= 0)
            {
                throw new InvalidOperationException("The bill split no longer has an amount to collect.");
            }

            PaymentOrder? paymentOrder = await dbContext.PaymentOrders
                .AsNoTracking()
                .Where(order => order.BillSplitId == split.Id && order.Status == PaymentOrderStatus.Pending)
                .OrderByDescending(order => order.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (paymentOrder is null ||
                string.IsNullOrWhiteSpace(paymentOrder.QrImageUrl) ||
                string.IsNullOrWhiteSpace(paymentOrder.PaymentUrl))
            {
                throw new InvalidOperationException(
                    "The PayOS payment order is missing. Refusing to send a direct-to-owner QR because it cannot update Splitly automatically.");
            }

            decimal amount = paymentOrder.Amount;
            string transferContent = split.PaymentCode ?? string.Empty;
            string subject = job.Type == EmailJobType.PaymentReminder
                ? $"Payment reminder: {bill.Title}"
                : $"Payment request: {bill.Title}";

            string safeBillTitle = WebUtility.HtmlEncode(bill.Title) ?? string.Empty;
            string safeMemberName = WebUtility.HtmlEncode(split.Member.FullName) ?? string.Empty;
            string safeTransferContent = WebUtility.HtmlEncode(transferContent) ?? string.Empty;
            string safeQrUrl = WebUtility.HtmlEncode(paymentOrder.QrImageUrl) ?? string.Empty;
            string safePaymentUrl = WebUtility.HtmlEncode(paymentOrder.PaymentUrl) ?? string.Empty;
            string billUrl = $"{baseUrl}/bills/{bill.Id}";
            string amountText = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

            string body = $"""
                <!doctype html>
                <html>
                <body style="font-family:Arial,sans-serif;color:#1f2937;line-height:1.5">
                  <div style="max-width:620px;margin:0 auto;padding:24px">
                    <h2 style="margin-bottom:8px">{safeBillTitle}</h2>
                    <p>Hi {safeMemberName}, you need to pay <strong>{amountText} VND</strong>.</p>
                    <p>Scan this PayOS/VietQR payment code with your banking app:</p>
                    <p style="text-align:center;margin:24px 0">
                      <img src="{safeQrUrl}" alt="PayOS VietQR payment code" width="360" style="max-width:100%;height:auto" />
                    </p>
                    <p><strong>Transfer content:</strong> {safeTransferContent}</p>
                    <p style="margin:24px 0">
                      <a href="{safePaymentUrl}" style="display:inline-block;padding:12px 18px;background:#111827;color:white;text-decoration:none;border-radius:8px">Open PayOS checkout</a>
                    </p>
                    <p>Use this QR or checkout link so PayOS can notify Splitly after payment and your bill status can update automatically.</p>
                    <p><a href="{WebUtility.HtmlEncode(billUrl)}">Open bill details</a></p>
                  </div>
                </body>
                </html>
                """;

            return new EmailMessage(subject, body, true);
        }

        if (job.RelatedEntityType == nameof(Bill))
        {
            Bill? bill = await dbContext.Bills.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (bill is null)
            {
                throw new InvalidOperationException("Related bill was not found.");
            }

            return job.Type switch
            {
                EmailJobType.BillInvitation => new EmailMessage(
                    $"Bill invitation: {bill.Title}",
                    $"You were added to {bill.Title}. View it at {baseUrl}/bills/{bill.Id}.",
                    false),
                EmailJobType.BillCancelled => new EmailMessage(
                    $"Bill cancelled: {bill.Title}",
                    $"The bill {bill.Title} was cancelled.",
                    false),
                _ => new EmailMessage(
                    $"Bill Split: {bill.Title}",
                    $"You have an update for {bill.Title}. View it at {baseUrl}/bills/{bill.Id}.",
                    false)
            };
        }

        if (job.RelatedEntityType == nameof(ExpenseGroup))
        {
            ExpenseGroup? group = await dbContext.ExpenseGroups.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (group is null)
            {
                throw new InvalidOperationException("Related group was not found.");
            }

            return new EmailMessage(
                $"Invitation to {group.Name}",
                $"You were invited to {group.Name}. Sign in at {baseUrl}/login.",
                false);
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

            return new EmailMessage(
                "Payment confirmed",
                $"Payment {payment.Id} for {payment.Amount} was confirmed for {payment.BillSplit.Bill.Title}.",
                false);
        }

        throw new InvalidOperationException("Email job entity type is unsupported.");
    }

    private async Task SendAsync(
        string recipient,
        string subject,
        string body,
        bool isHtml,
        CancellationToken cancellationToken)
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
        using var message = new MailMessage(from, recipient)
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = isHtml
        };
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            Credentials = string.IsNullOrWhiteSpace(username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(username, password)
        };
        await client.SendMailAsync(message, cancellationToken);
    }

    private sealed record EmailMessage(string Subject, string Body, bool IsHtml);
}
