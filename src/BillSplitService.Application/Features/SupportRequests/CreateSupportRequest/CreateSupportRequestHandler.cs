using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;
using BillSplitService.Domain.Entities;
using BillSplitService.Domain.Enums;

namespace BillSplitService.Application.Features.SupportRequests.CreateSupportRequest;

public sealed class CreateSupportRequestHandler(
    IRepository<SupportRequest> supportRequestRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<Guid>> HandleAsync(
        Guid? currentMemberId,
        string contactEmail,
        string typeName,
        Guid? billId,
        Guid? paymentOrderId,
        string description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(contactEmail) || !contactEmail.Contains('@'))
        {
            return Result<Guid>.Failure(ResultErrorType.Validation, "InvalidEmail", "Contact email address is invalid.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return Result<Guid>.Failure(ResultErrorType.Validation, "InvalidDescription", "Description is required.");
        }

        if (!Enum.TryParse<SupportRequestType>(typeName, ignoreCase: true, out var type))
        {
            return Result<Guid>.Failure(ResultErrorType.Validation, "InvalidType", $"Support request type '{typeName}' is invalid.");
        }

        DateTimeOffset now = clock.UtcNow;
        SupportRequest request = new(
            currentMemberId,
            contactEmail,
            type,
            billId,
            paymentOrderId,
            description,
            now);

        await supportRequestRepository.AddAsync(request, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(request.Id);
    }
}
