using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Admin.ManualResolvePayout;

public sealed class ManualResolvePayoutHandler(
    IPayoutRepository payoutRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        Guid actorMemberId,
        Guid payoutId,
        Request request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ResolutionNote);

        Payout? payout = await payoutRepository.GetByIdForUpdateAsync(payoutId, cancellationToken);
        if (payout is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "PayoutNotFound", "Payout was not found.");
        }

        if (payout.Status == PayoutStatus.Settled)
        {
            return Result<bool>.Failure(ResultErrorType.Conflict, "PayoutAlreadySettled", "Payout is already settled.");
        }

        DateTimeOffset now = clock.UtcNow;
        payout.ResolveManually(request.ResolutionNote, now);

        await auditRepository.AddAsync(
            new AuditLog(actorMemberId, "PayoutManuallyResolved", nameof(Payout), payout.Id, now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    public sealed record Request(string ResolutionNote);
}
