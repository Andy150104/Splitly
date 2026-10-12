using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.Admin.UpdateSupportRequestStatus;

public sealed class UpdateSupportRequestStatusHandler(
    IRepository<SupportRequest> supportRequestRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        Guid requestId,
        string newStatusName,
        string? resolutionNote,
        Guid adminMemberId,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<SupportRequestStatus>(newStatusName, ignoreCase: true, out var targetStatus))
        {
            return Result<bool>.Failure(ResultErrorType.Validation, "InvalidStatus", $"Status '{newStatusName}' is invalid.");
        }

        if (targetStatus == SupportRequestStatus.Pending)
        {
            return Result<bool>.Failure(
                ResultErrorType.Validation,
                "InvalidStatus",
                "Pending is the initial status and cannot be selected as an update target.");
        }

        SupportRequest? request = await supportRequestRepository.GetByIdForUpdateAsync(requestId, cancellationToken);
        if (request is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "RequestNotFound", "Support request was not found.");
        }

        if (request.Status == targetStatus)
        {
            return Result<bool>.Success(true);
        }

        if (!request.CanTransitionTo(targetStatus))
        {
            return Result<bool>.Failure(
                ResultErrorType.Conflict,
                "InvalidStatusTransition",
                $"Support request cannot transition from '{request.Status}' to '{targetStatus}'.");
        }

        if (targetStatus is SupportRequestStatus.Resolved or SupportRequestStatus.Dismissed &&
            string.IsNullOrWhiteSpace(resolutionNote))
        {
            return Result<bool>.Failure(
                ResultErrorType.Validation,
                "ResolutionNoteRequired",
                "Resolution note is required when resolving or dismissing a support request.");
        }

        DateTimeOffset now = clock.UtcNow;
        request.UpdateStatus(targetStatus, resolutionNote, adminMemberId, now);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
