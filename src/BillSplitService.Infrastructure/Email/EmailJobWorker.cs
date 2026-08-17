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
        logger.LogInformation("EmailJobWorker starting execution...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingJobsAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled error in EmailJobWorker execution loop");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessPendingJobsAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BillSplitDbContext>();

        List<EmailJob> pendingJobs = await dbContext.EmailJobs
            .Where(job => job.Status == EmailJobStatus.Pending)
            .OrderBy(job => job.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);

        if (pendingJobs.Count == 0)
        {
            return;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        List<EmailTemplate> templates = await dbContext.EmailTemplates.AsNoTracking().ToListAsync(cancellationToken);

        foreach (EmailJob job in pendingJobs)
        {
            job.MarkProcessing();
            await dbContext.SaveChangesAsync(cancellationToken);

            try
            {
                EmailTemplate? template = templates.FirstOrDefault(t => t.Type == job.Type);
                EmailMessage message = await BuildEmailMessageAsync(job, template, dbContext, cancellationToken);
                await SendAsync(job.Recipient, message.Subject, message.Body, message.IsHtml, cancellationToken);
                job.MarkSent(DateTimeOffset.UtcNow);
                logger.LogInformation("Successfully sent email job {JobId} to {Recipient}", job.Id, job.Recipient);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Failed processing email job {JobId}", job.Id);
                job.MarkFailed(exception.Message, DateTimeOffset.UtcNow);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<EmailMessage> BuildEmailMessageAsync(
        EmailJob job,
        EmailTemplate? dbTemplate,
        BillSplitDbContext dbContext,
        CancellationToken cancellationToken)
    {
        string baseUrl = configuration["App:BaseUrl"] ?? "http://localhost:5173";

        if (job.RelatedEntityType == nameof(LoginCode))
        {
            LoginCode? loginCode = await dbContext.LoginCodes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (loginCode is null)
            {
                throw new InvalidOperationException("Related login code was not found.");
            }

            if (dbTemplate is not null)
            {
                string subject = RenderTemplate(dbTemplate.SubjectTemplate, new Dictionary<string, string>
                {
                    { "LoginCode", loginCode.Code }
                });

                string body = RenderTemplate(dbTemplate.BodyTemplate, new Dictionary<string, string>
                {
                    { "LoginCode", loginCode.Code },
                    { "Email", loginCode.Email }
                });

                return new EmailMessage(subject, body, dbTemplate.IsHtml);
            }

            string fallbackBody = $"""
                <!doctype html>
                <html lang="vi">
                <head>
                  <meta charset="utf-8">
                  <meta name="viewport" content="width=device-width, initial-scale=1.0">
                  <title>Mã đăng nhập Splitly</title>
                </head>
                <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#0F172A">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                    <tr>
                      <td align="center">
                        <table role="presentation" width="100%" style="max-width:580px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08);border:1px solid #E2E8F0">
                          <tr>
                            <td style="background:linear-gradient(135deg, #0F172A 0%, #1E293B 100%);padding:36px 40px">
                              <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px">Splitly</div>
                            </td>
                          </tr>
                          <tr>
                            <td style="padding:40px;text-align:center">
                              <h1 style="margin:0 0 12px;font-size:22px;font-weight:800;color:#0F172A">Mã Xác Nhận Đăng Nhập</h1>
                              <p style="margin:0 0 24px;font-size:15px;color:#475569">Mã đăng nhập an toàn của bạn có hiệu lực trong 15 phút:</p>
                              <div style="display:inline-block;padding:16px 32px;background:#F1F5F9;border:2px dashed #6366F1;border-radius:16px;margin-bottom:24px">
                                <span style="font-size:32px;font-weight:900;color:#4F46E5;font-family:monospace;letter-spacing:6px">{loginCode.Code}</span>
                              </div>
                              <p style="margin:0;font-size:13px;color:#94A3B8">Vui lòng không chia sẻ mã này cho bất kỳ ai.</p>
                            </td>
                          </tr>
                        </table>
                      </td>
                    </tr>
                  </table>
                </body>
                </html>
                """;

            return new EmailMessage($"Mã đăng nhập Splitly của bạn: {loginCode.Code}", fallbackBody, true);
        }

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
            string safeBillTitle = WebUtility.HtmlEncode(bill.Title) ?? string.Empty;
            string safeMemberName = WebUtility.HtmlEncode(split.Member.FullName) ?? string.Empty;
            string safeTransferContent = WebUtility.HtmlEncode(transferContent) ?? string.Empty;
            string safeQrUrl = WebUtility.HtmlEncode(paymentOrder.QrImageUrl) ?? string.Empty;
            string safePaymentUrl = WebUtility.HtmlEncode(paymentOrder.PaymentUrl) ?? string.Empty;
            string billUrl = $"{baseUrl}/bills/{bill.Id}?email={Uri.EscapeDataString(split.EmailSnapshot)}&billId={bill.Id}";
            string amountText = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

            if (dbTemplate is not null)
            {
                string subject = RenderTemplate(dbTemplate.SubjectTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", bill.Title },
                    { "MemberName", split.Member.FullName },
                    { "AmountText", amountText }
                });

                string body = RenderTemplate(dbTemplate.BodyTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", safeBillTitle },
                    { "MemberName", safeMemberName },
                    { "AmountText", amountText },
                    { "QrImageUrl", safeQrUrl },
                    { "PaymentUrl", safePaymentUrl },
                    { "PaymentCode", safeTransferContent },
                    { "BillUrl", WebUtility.HtmlEncode(billUrl) ?? string.Empty }
                });

                return new EmailMessage(subject, body, dbTemplate.IsHtml);
            }

            string defaultSubject = job.Type == EmailJobType.PaymentReminder
                ? $"Payment reminder: {bill.Title}"
                : $"Payment request: {bill.Title}";

            string defaultBody = $"""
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

            return new EmailMessage(defaultSubject, defaultBody, true);
        }

        if (job.RelatedEntityType == nameof(Bill))
        {
            Bill? bill = await dbContext.Bills.AsNoTracking().SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (bill is null)
            {
                throw new InvalidOperationException("Related bill was not found.");
            }

            string billUrl = $"{baseUrl}/bills/{bill.Id}?email={Uri.EscapeDataString(job.Recipient)}&billId={bill.Id}";

            if (dbTemplate is not null)
            {
                string subject = RenderTemplate(dbTemplate.SubjectTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", bill.Title }
                });

                string body = RenderTemplate(dbTemplate.BodyTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", bill.Title },
                    { "BillUrl", billUrl },
                    { "BaseUrl", baseUrl }
                });

                return new EmailMessage(subject, body, dbTemplate.IsHtml);
            }

            return job.Type switch
            {
                EmailJobType.BillInvitation => new EmailMessage(
                    $"Bill invitation: {bill.Title}",
                    $"You were added to {bill.Title}. View it at {billUrl}.",
                    false),
                EmailJobType.BillCancelled => new EmailMessage(
                    $"Bill cancelled: {bill.Title}",
                    $"The bill {bill.Title} was cancelled.",
                    false),
                _ => new EmailMessage(
                    $"Bill Split: {bill.Title}",
                    $"You have an update for {bill.Title}. View it at {billUrl}.",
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

            string groupUrl = $"{baseUrl}/login?email={Uri.EscapeDataString(job.Recipient)}&redirectTo=/groups/{group.Id}";

            if (dbTemplate is not null)
            {
                string subject = RenderTemplate(dbTemplate.SubjectTemplate, new Dictionary<string, string>
                {
                    { "GroupName", group.Name }
                });

                string body = RenderTemplate(dbTemplate.BodyTemplate, new Dictionary<string, string>
                {
                    { "GroupName", group.Name },
                    { "BaseUrl", baseUrl },
                    { "GroupUrl", groupUrl }
                });

                return new EmailMessage(subject, body, dbTemplate.IsHtml);
            }

            return new EmailMessage(
                $"Invitation to {group.Name}",
                $"You were invited to {group.Name}. Sign in at {groupUrl}.",
                false);
        }

        if (job.RelatedEntityType == nameof(Payment))
        {
            Payment? payment = await dbContext.Payments
                .AsNoTracking()
                .Include(item => item.BillSplit)
                .ThenInclude(split => split.Bill)
                .Include(item => item.BillSplit)
                .ThenInclude(split => split.Member)
                .SingleOrDefaultAsync(item => item.Id == job.RelatedEntityId, cancellationToken);
            if (payment is null)
            {
                throw new InvalidOperationException("Related payment was not found.");
            }

            Bill bill = payment.BillSplit.Bill;
            string amountText = payment.Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            string safeBillTitle = WebUtility.HtmlEncode(bill.Title) ?? string.Empty;
            string safeMemberName = WebUtility.HtmlEncode(payment.BillSplit.Member.FullName) ?? string.Empty;
            string safeMethod = WebUtility.HtmlEncode(payment.Method) ?? string.Empty;
            string billUrl = $"{baseUrl}/bills/{bill.Id}?email={Uri.EscapeDataString(job.Recipient)}&billId={bill.Id}";

            if (dbTemplate is not null)
            {
                string subject = RenderTemplate(dbTemplate.SubjectTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", bill.Title },
                    { "MemberName", payment.BillSplit.Member.FullName },
                    { "AmountText", amountText }
                });

                string body = RenderTemplate(dbTemplate.BodyTemplate, new Dictionary<string, string>
                {
                    { "BillTitle", safeBillTitle },
                    { "MemberName", safeMemberName },
                    { "AmountText", amountText },
                    { "PaymentMethod", safeMethod },
                    { "PaidAtUtc", payment.PaidAtUtc.ToString("yyyy-MM-dd HH:mm:ss") },
                    { "BillUrl", WebUtility.HtmlEncode(billUrl) ?? string.Empty }
                });

                return new EmailMessage(subject, body, dbTemplate.IsHtml);
            }

            string defaultBody = $"""
                <!doctype html>
                <html>
                <body style="font-family:Arial,sans-serif;color:#1f2937;line-height:1.5">
                  <div style="max-width:620px;margin:0 auto;padding:24px;border:1px solid #e5e7eb;border-radius:12px">
                    <h2 style="color:#059669;margin-bottom:8px">✓ Payment Confirmed</h2>
                    <p>Hi {safeMemberName}, your payment for <strong>{safeBillTitle}</strong> has been successfully received!</p>
                    <div style="background:#f3f4f6;padding:16px;border-radius:8px;margin:16px 0">
                      <p style="margin:4px 0"><strong>Amount Paid:</strong> {amountText} VND</p>
                      <p style="margin:4px 0"><strong>Payment Method:</strong> {safeMethod}</p>
                      <p style="margin:4px 0"><strong>Date:</strong> {payment.PaidAtUtc:yyyy-MM-dd HH:mm:ss} UTC</p>
                    </div>
                    <p style="margin-top:20px"><a href="{WebUtility.HtmlEncode(billUrl)}" style="display:inline-block;padding:10px 16px;background:#059669;color:white;text-decoration:none;border-radius:6px">View Updated Bill</a></p>
                  </div>
                </body>
                </html>
                """;

            return new EmailMessage($"Payment confirmed: {bill.Title}", defaultBody, true);
        }

        throw new InvalidOperationException("Email job entity type is unsupported.");
    }

    private static string RenderTemplate(string template, IReadOnlyDictionary<string, string> placeholders)
    {
        string result = template;
        foreach (var (key, value) in placeholders)
        {
            result = result.Replace($"{{{{{key}}}}}", value, StringComparison.OrdinalIgnoreCase);
        }
        return result;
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
