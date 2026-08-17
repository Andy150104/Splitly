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

        SupportRequest? request = await supportRequestRepository.GetByIdAsync(requestId, cancellationToken);
        if (request is null)
        {
            return Result<bool>.Failure(ResultErrorType.NotFound, "RequestNotFound", "Support request was not found.");
        }

        DateTimeOffset now = clock.UtcNow;
        request.UpdateStatus(targetStatus, resolutionNote, adminMemberId, now);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
