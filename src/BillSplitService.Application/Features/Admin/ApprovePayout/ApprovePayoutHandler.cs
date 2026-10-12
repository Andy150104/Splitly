using System.Text.Json;
using System.Data;
using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Admin.ApprovePayout;

public sealed class ApprovePayoutHandler(
    IPayoutRepository payoutRepository,
    IOutboxMessageRepository outboxMessageRepository,
    IRepository<AuditLog> auditRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<Result<bool>> HandleAsync(Guid actorMemberId, Guid payoutId, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            Payout? payout = await payoutRepository.GetByIdForUpdateAsync(payoutId, token);
            if (payout is null)
                return Result<bool>.Failure(ResultErrorType.NotFound, "PayoutNotFound", "Payout was not found.");
            if (payout.Status is PayoutStatus.Pending or PayoutStatus.Processing or PayoutStatus.Settled)
                return Result<bool>.Success(true);
            if (payout.Status != PayoutStatus.AwaitingApproval)
                return Result<bool>.Failure(ResultErrorType.Conflict, "InvalidPayoutState", "This payout cannot be approved.");

            payout.Approve();
            DateTimeOffset now = clock.UtcNow;
            string payload = JsonSerializer.Serialize(new
            {
                payout.PaymentOrderId, payout.BeneficiaryMemberId, Amount = payout.GrossAmount,
                payout.BankBin, payout.BankCode, payout.AccountNumber, payout.AccountHolderName
            });
            await outboxMessageRepository.AddAsync(new OutboxMessage("ApprovedPayout", payload, now), token);
            await auditRepository.AddAsync(new AuditLog(actorMemberId, "PayoutApproved", nameof(Payout), payout.Id, now), token);
            return Result<bool>.Success(true);
        }, IsolationLevel.Serializable, cancellationToken);
}
