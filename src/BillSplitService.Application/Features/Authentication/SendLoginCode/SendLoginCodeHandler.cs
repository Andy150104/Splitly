using System.Security.Cryptography;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Authentication.SendLoginCode;

public sealed class SendLoginCodeHandler(
    IRepository<LoginCode> loginCodeRepository,
    IRepository<EmailJob> emailJobRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return Result<bool>.Failure(ResultErrorType.Validation, "InvalidEmail", "Email address is invalid.");
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        DateTimeOffset now = clock.UtcNow;
        DateTimeOffset expiresAt = now.AddMinutes(15);

        // Generate 10-character readable alphanumeric OTP passcode e.g. SL-82A9-K4M7
        string rawCode = $"SL-{RandomNumberGenerator.GetInt32(1000, 9999)}-{RandomNumberGenerator.GetInt32(1000, 9999)}";

        LoginCode loginCode = new(normalizedEmail, rawCode, expiresAt, now);
        await loginCodeRepository.AddAsync(loginCode, cancellationToken);

        // Create EmailJob for sending passcode email
        EmailJob emailJob = new(
            normalizedEmail,
            EmailJobType.LoginCode,
            nameof(LoginCode),
            loginCode.Id,
            now);
        await emailJobRepository.AddAsync(emailJob, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
