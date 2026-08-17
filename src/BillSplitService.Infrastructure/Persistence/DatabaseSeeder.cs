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
        await SeedDefaultEmailTemplatesAsync(dbContext, cancellationToken);
        await EnsureAdminAccountAsync(dbContext, "tranduyanh7766@gmail.com", "Tran Duy Anh", cancellationToken);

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

    private static async Task SeedDefaultEmailTemplatesAsync(BillSplitDbContext dbContext, CancellationToken cancellationToken)
    {
        string paymentRequestHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Yêu cầu thanh toán hóa đơn</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #0F172A 0%, #1E293B 100%);padding:36px 40px">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td>
                                <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                                <div style="font-size:12px;font-weight:600;color:#94A3B8;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                              </td>
                              <td align="right">
                                <span style="font-size:11px;font-weight:700;color:#38BDF8;background:rgba(56,189,248,0.12);padding:6px 12px;border-radius:20px;border:1px solid rgba(56,189,248,0.3);letter-spacing:0.5px">✓ PAYOS VERIFIED</span>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="font-size:13px;font-weight:700;color:#6366F1;text-transform:uppercase;letter-spacing:1px;margin-bottom:8px">Yêu Cầu Thanh Toán</div>
                          <h1 style="margin:0 0 16px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px;line-height:1.25">Chi trả hóa đơn {{BillTitle}}</h1>
                          <p style="margin:0 0 28px;font-size:15px;color:#475569;line-height:1.6">Xin chào <strong style="color:#0F172A">{{MemberName}}</strong>, bạn có khoản chi cần thanh toán cho hóa đơn này. Vui lòng quét mã QR hoặc sử dụng liên kết PayOS bên dưới để hoàn tất.</p>
                          
                          <!-- Amount Summary Card -->
                          <div style="background:linear-gradient(180deg, #F8FAFC 0%, #F1F5F9 100%);border:1px solid #E2E8F0;border-radius:16px;padding:24px;text-align:center;margin-bottom:32px">
                            <span style="font-size:12px;font-weight:700;color:#64748B;text-transform:uppercase;letter-spacing:1px">Số tiền phân bổ của bạn</span>
                            <div style="font-size:36px;font-weight:900;color:#0F172A;margin-top:6px;letter-spacing:-1px">{{AmountText}} <span style="font-size:20px;font-weight:700;color:#64748B">VNĐ</span></div>
                          </div>

                          <!-- QR Code Presentation Box -->
                          <div style="background:#FFFFFF;border:2px solid #E2E8F0;border-radius:20px;padding:28px;text-align:center;margin-bottom:32px;box-shadow:0 4px 12px rgba(0,0,0,0.02)">
                            <div style="font-size:12px;font-weight:800;color:#475569;text-transform:uppercase;letter-spacing:0.8px;margin-bottom:16px"> Quét mã VietQR bằng ứng dụng Ngân Hàng / Ví Điện Tử</div>
                            <div style="display:inline-block;padding:12px;background:#FFFFFF;border-radius:16px;border:1px solid #E2E8F0;box-shadow:0 10px 20px rgba(0,0,0,0.06)">
                              <img src="{{QrImageUrl}}" alt="Mã QR Thanh Toán VietQR PayOS" width="280" style="display:block;width:100%;max-width:280px;height:auto;border-radius:10px" />
                            </div>
                            <div style="margin-top:20px;padding:12px 20px;background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;display:inline-block">
                              <span style="font-size:13px;color:#64748B">Nội dung chuyển khoản: </span>
                              <span style="font-size:15px;font-weight:800;color:#4F46E5;font-family:Consolas, Monaco, monospace;letter-spacing:0.5px">{{PaymentCode}}</span>
                            </div>
                          </div>

                          <!-- Primary CTA Button -->
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin-bottom:28px">
                            <tr>
                              <td align="center">
                                <a href="{{PaymentUrl}}" target="_blank" style="display:inline-block;width:100%;max-width:320px;padding:16px 28px;background:linear-gradient(135deg, #4F46E5 0%, #6366F1 100%);color:#FFFFFF;font-size:16px;font-weight:700;text-decoration:none;text-align:center;border-radius:12px;box-shadow:0 10px 20px -5px rgba(79,70,229,0.4);box-sizing:border-box">💳 Mở Trang Thanh Toán PayOS</a>
                              </td>
                            </tr>
                            <tr>
                              <td align="center" style="padding-top:14px">
                                <a href="{{BillUrl}}" target="_blank" style="font-size:14px;font-weight:600;color:#4F46E5;text-decoration:none">Xem chi tiết hóa đơn trên Splitly &rarr;</a>
                              </td>
                            </tr>
                          </table>

                          <!-- Security Notice Card -->
                          <div style="background-color:#EFF6FF;border:1px solid #BFDBFE;border-radius:12px;padding:14px 18px;display:flex;align-items:center">
                            <p style="margin:0;font-size:13px;color:#1E40AF;line-height:1.5">🔒 <strong>Giao dịch an toàn:</strong> Sau khi chuyển khoản thành công, PayOS sẽ tự động xác nhận và gạch nợ trên hệ thống Splitly mà bạn không cần chụp ảnh màn hình.</p>
                          </div>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        string paymentReminderHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Nhắc nhở thanh toán hóa đơn</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #0F172A 0%, #1E293B 100%);padding:36px 40px">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td>
                                <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                                <div style="font-size:12px;font-weight:600;color:#94A3B8;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                              </td>
                              <td align="right">
                                <span style="font-size:11px;font-weight:700;color:#FBBF24;background:rgba(251,191,36,0.15);padding:6px 12px;border-radius:20px;border:1px solid rgba(251,191,36,0.3);letter-spacing:0.5px">⏰ PAYMENT REMINDER</span>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="font-size:13px;font-weight:700;color:#D97706;text-transform:uppercase;letter-spacing:1px;margin-bottom:8px">Nhắc Nhở Thanh Toán</div>
                          <h1 style="margin:0 0 16px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px;line-height:1.25">Hóa đơn {{BillTitle}} chưa hoàn tất</h1>
                          <p style="margin:0 0 28px;font-size:15px;color:#475569;line-height:1.6">Xin chào <strong style="color:#0F172A">{{MemberName}}</strong>, bạn vẫn còn khoản nợ chưa thanh toán cho hóa đơn này. Vui lòng hoàn tất thanh toán để chủ hóa đơn tổng kết chi tiêu.</p>
                          
                          <!-- Amount Summary Card -->
                          <div style="background:linear-gradient(180deg, #FFFBEB 0%, #FEF3C7 100%);border:1px solid #FDE68A;border-radius:16px;padding:24px;text-align:center;margin-bottom:32px">
                            <span style="font-size:12px;font-weight:700;color:#B45309;text-transform:uppercase;letter-spacing:1px">Số tiền cần thanh toán</span>
                            <div style="font-size:36px;font-weight:900;color:#78350F;margin-top:6px;letter-spacing:-1px">{{AmountText}} <span style="font-size:20px;font-weight:700;color:#B45309">VN\.D</span></div>
                          </div>

                          <!-- QR Code Presentation Box -->
                          <div style="background:#FFFFFF;border:2px solid #E2E8F0;border-radius:20px;padding:28px;text-align:center;margin-bottom:32px">
                            <div style="font-size:12px;font-weight:800;color:#475569;text-transform:uppercase;letter-spacing:0.8px;margin-bottom:16px">Quét mã VietQR bằng ứng dụng Ngân Hàng / Ví Điện Tử</div>
                            <div style="display:inline-block;padding:12px;background:#FFFFFF;border-radius:16px;border:1px solid #E2E8F0;box-shadow:0 10px 20px rgba(0,0,0,0.06)">
                              <img src="{{QrImageUrl}}" alt="Mã QR Thanh Toán VietQR PayOS" width="280" style="display:block;width:100%;max-width:280px;height:auto;border-radius:10px" />
                            </div>
                            <div style="margin-top:20px;padding:12px 20px;background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;display:inline-block">
                              <span style="font-size:13px;color:#64748B">Nội dung chuyển khoản: </span>
                              <span style="font-size:15px;font-weight:800;color:#D97706;font-family:Consolas, Monaco, monospace;letter-spacing:0.5px">{{PaymentCode}}</span>
                            </div>
                          </div>

                          <!-- Primary CTA Button -->
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin-bottom:28px">
                            <tr>
                              <td align="center">
                                <a href="{{PaymentUrl}}" target="_blank" style="display:inline-block;width:100%;max-width:320px;padding:16px 28px;background:linear-gradient(135deg, #D97706 0%, #F59E0B 100%);color:#FFFFFF;font-size:16px;font-weight:700;text-decoration:none;text-align:center;border-radius:12px;box-shadow:0 10px 20px -5px rgba(217,119,6,0.4);box-sizing:border-box">💳 Thanh Toán Ngay Qua PayOS</a>
                              </td>
                            </tr>
                            <tr>
                              <td align="center" style="padding-top:14px">
                                <a href="{{BillUrl}}" target="_blank" style="font-size:14px;font-weight:600;color:#D97706;text-decoration:none">Xem chi tiết hóa đơn trên Splitly &rarr;</a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        string paymentConfirmationHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Xác nhận thanh toán thành công</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #065F46 0%, #059669 100%);padding:36px 40px">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td>
                                <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                                <div style="font-size:12px;font-weight:600;color:#A7F3D0;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                              </td>
                              <td align="right">
                                <span style="font-size:11px;font-weight:700;color:#34D399;background:rgba(52,211,153,0.2);padding:6px 12px;border-radius:20px;border:1px solid rgba(52,211,153,0.3);letter-spacing:0.5px">✓ PAYMENT CONFIRMED</span>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="text-align:center;margin-bottom:32px">
                            <div style="display:inline-block;width:64px;height:64px;background:#D1FAE5;border-radius:50%;line-height:64px;color:#059669;font-size:32px;font-weight:bold;margin-bottom:16px;box-shadow:0 4px 12px rgba(5,150,105,0.2)">✓</div>
                            <h1 style="margin:0 0 8px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px">Thanh Toán Thành Công!</h1>
                            <p style="margin:0;font-size:15px;color:#475569">Cảm ơn <strong style="color:#0F172A">{{MemberName}}</strong>, khoản chi trả của bạn đã được xác nhận và gạch nợ tự động.</p>
                          </div>

                          <!-- Receipt Data Grid -->
                          <div style="background-color:#F8FAFC;border:1px solid #E2E8F0;border-radius:16px;padding:24px;margin-bottom:32px">
                            <div style="font-size:12px;font-weight:700;color:#64748B;text-transform:uppercase;letter-spacing:0.8px;margin-bottom:16px">Biên Lai Xác Nhận Thanh Toán</div>
                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                              <tr>
                                <td style="padding:10px 0;font-size:14px;color:#64748B;border-bottom:1px solid #E2E8F0">Tên hóa đơn:</td>
                                <td style="padding:10px 0;font-size:14px;font-weight:700;color:#0F172A;text-align:right;border-bottom:1px solid #E2E8F0">{{BillTitle}}</td>
                              </tr>
                              <tr>
                                <td style="padding:10px 0;font-size:14px;color:#64748B;border-bottom:1px solid #E2E8F0">Số tiền đã trả:</td>
                                <td style="padding:10px 0;font-size:18px;font-weight:900;color:#059669;text-align:right;border-bottom:1px solid #E2E8F0">{{AmountText}} VNĐ</td>
                              </tr>
                              <tr>
                                <td style="padding:10px 0;font-size:14px;color:#64748B;border-bottom:1px solid #E2E8F0">Phương thức:</td>
                                <td style="padding:10px 0;font-size:14px;font-weight:600;color:#334155;text-align:right;border-bottom:1px solid #E2E8F0">{{PaymentMethod}}</td>
                              </tr>
                              <tr>
                                <td style="padding:10px 0;font-size:14px;color:#64748B">Thời gian xác nhận:</td>
                                <td style="padding:10px 0;font-size:14px;color:#334155;text-align:right">{{PaidAtUtc}}</td>
                              </tr>
                            </table>
                          </div>

                          <!-- Primary CTA Button -->
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td align="center">
                                <a href="{{BillUrl}}" target="_blank" style="display:inline-block;padding:14px 28px;background:linear-gradient(135deg, #059669 0%, #10B981 100%);color:#FFFFFF;font-size:15px;font-weight:700;text-decoration:none;border-radius:12px;box-shadow:0 10px 20px -5px rgba(5,150,105,0.4)">Xem Chi Tiết Hóa Đơn</a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        string billInvitationHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Lời mời tham gia hóa đơn</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #0F172A 0%, #1E293B 100%);padding:36px 40px">
                          <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                          <div style="font-size:12px;font-weight:600;color:#94A3B8;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="font-size:13px;font-weight:700;color:#6366F1;text-transform:uppercase;letter-spacing:1px;margin-bottom:8px">Thông Báo Hóa Đơn Mới</div>
                          <h1 style="margin:0 0 16px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px">Bạn được thêm vào hóa đơn {{BillTitle}}</h1>
                          <p style="margin:0 0 28px;font-size:15px;color:#475569;line-height:1.6">Một khoản chi tiêu mới vừa được khởi tạo và chia cho bạn trên ứng dụng Splitly. Hãy đăng nhập để kiểm tra chi tiết phân bổ.</p>
                          
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin-bottom:12px">
                            <tr>
                              <td align="center">
                                <a href="{{BillUrl}}" target="_blank" style="display:inline-block;padding:16px 28px;background:linear-gradient(135deg, #4F46E5 0%, #6366F1 100%);color:#FFFFFF;font-size:15px;font-weight:700;text-decoration:none;border-radius:12px;box-shadow:0 10px 20px -5px rgba(79,70,229,0.4)">🚀 Đăng Nhập & Xem Hóa Đơn</a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        string groupInvitationHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Lời mời tham gia nhóm</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #0F172A 0%, #1E293B 100%);padding:36px 40px">
                          <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                          <div style="font-size:12px;font-weight:600;color:#94A3B8;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="font-size:13px;font-weight:700;color:#6366F1;text-transform:uppercase;letter-spacing:1px;margin-bottom:8px">Lời Mời Tham Gia Nhóm</div>
                          <h1 style="margin:0 0 16px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px">Bạn được mời vào nhóm {{GroupName}}</h1>
                          <p style="margin:0 0 28px;font-size:15px;color:#475569;line-height:1.6">Bạn đã được thêm vào nhóm chi tiêu chung trên Splitly để cùng quản lý và chia sẻ hóa đơn tự động.</p>
                          
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin-bottom:12px">
                            <tr>
                              <td align="center">
                                <a href="{{BaseUrl}}/login" target="_blank" style="display:inline-block;padding:16px 28px;background:linear-gradient(135deg, #4F46E5 0%, #6366F1 100%);color:#FFFFFF;font-size:15px;font-weight:700;text-decoration:none;border-radius:12px;box-shadow:0 10px 20px -5px rgba(79,70,229,0.4)">👥 Tham Gia Nhóm Ngay</a>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        string billCancelledHtml = """
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <title>Thông báo hủy hóa đơn</title>
            </head>
            <body style="margin:0;padding:0;background-color:#F8FAFC;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;-webkit-font-smoothing:antialiased;color:#0F172A">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background-color:#F8FAFC;padding:48px 12px">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" style="max-width:600px;background-color:#FFFFFF;border-radius:20px;overflow:hidden;box-shadow:0 20px 25px -5px rgba(15,23,42,0.08),0 8px 10px -6px rgba(15,23,42,0.03);border:1px solid #E2E8F0">
                      
                      <!-- Enterprise Brand Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg, #334155 0%, #475569 100%);padding:36px 40px">
                          <div style="font-size:26px;font-weight:900;color:#FFFFFF;letter-spacing:-0.8px;line-height:1">Splitly</div>
                          <div style="font-size:12px;font-weight:600;color:#94A3B8;margin-top:4px;letter-spacing:0.5px;text-transform:uppercase">Smart Bill Settlement</div>
                        </td>
                      </tr>

                      <!-- Main Body Content -->
                      <tr>
                        <td style="padding:40px">
                          <div style="font-size:13px;font-weight:700;color:#64748B;text-transform:uppercase;letter-spacing:1px;margin-bottom:8px">Thông Báo Hủy Hóa Đơn</div>
                          <h1 style="margin:0 0 16px;font-size:24px;font-weight:800;color:#0F172A;letter-spacing:-0.5px">Hóa đơn {{BillTitle}} đã hủy</h1>
                          <p style="margin:0 0 28px;font-size:15px;color:#475569;line-height:1.6">Hóa đơn <strong>{{BillTitle}}</strong> đã được hủy bởi người tạo. Bạn không cần thực hiện thêm bất kỳ thao tác thanh toán nào cho hóa đơn này.</p>
                        </td>
                      </tr>

                      <!-- Enterprise Footer -->
                      <tr>
                        <td style="background-color:#F8FAFC;padding:28px 40px;border-top:1px solid #E2E8F0;text-align:center">
                          <p style="margin:0 0 8px;font-size:12px;font-weight:600;color:#64748B">Splitly Technologies Inc.</p>
                          <p style="margin:0;font-size:12px;color:#94A3B8;line-height:1.5">Email này được gửi tự động từ hệ thống quản lý hóa đơn Splitly. Vui lòng không phản hồi trực tiếp email này.</p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        var templateDefinitions = new[]
        {
            (Type: EmailJobType.PaymentRequest, Subject: "Payment request: {{BillTitle}}", Body: paymentRequestHtml, IsHtml: true),
            (Type: EmailJobType.PaymentReminder, Subject: "Payment reminder: {{BillTitle}}", Body: paymentReminderHtml, IsHtml: true),
            (Type: EmailJobType.PaymentConfirmation, Subject: "Payment confirmed: {{BillTitle}}", Body: paymentConfirmationHtml, IsHtml: true),
            (Type: EmailJobType.BillInvitation, Subject: "Bill invitation: {{BillTitle}}", Body: billInvitationHtml, IsHtml: true),
            (Type: EmailJobType.GroupInvitation, Subject: "Invitation to {{GroupName}}", Body: groupInvitationHtml, IsHtml: true),
            (Type: EmailJobType.BillCancelled, Subject: "Bill cancelled: {{BillTitle}}", Body: billCancelledHtml, IsHtml: true)
        };

        var existingTemplates = await dbContext.EmailTemplates.ToListAsync(cancellationToken);

        foreach (var def in templateDefinitions)
        {
            var existing = existingTemplates.FirstOrDefault(t => t.Type == def.Type);
            if (existing is null)
            {
                var template = new EmailTemplate(
                    def.Type,
                    def.Subject,
                    def.Body,
                    def.IsHtml,
                    SeededAtUtc);
                await dbContext.EmailTemplates.AddAsync(template, cancellationToken);
            }
            else
            {
                existing.Update(def.Subject, def.Body, def.IsHtml, DateTimeOffset.UtcNow);
            }
        }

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

    private static async Task EnsureAdminAccountAsync(
        BillSplitDbContext dbContext,
        string email,
        string fullName,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();
        Member? existingMember = await dbContext.Members
            .SingleOrDefaultAsync(m => m.Email == normalizedEmail, cancellationToken);

        if (existingMember is not null)
        {
            existingMember.PromoteToAdministrator();
            existingMember.ReplacePermissionOverrides([]);
            existingMember.Activate(DateTimeOffset.UtcNow);
        }
        else
        {
            var adminMember = CreateActiveMember(fullName, normalizedEmail, $"seed-google-{normalizedEmail.Split('@')[0]}");
            adminMember.PromoteToAdministrator();
            await dbContext.Members.AddAsync(adminMember, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string CreateSeedHash(string value) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
}
