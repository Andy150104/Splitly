using BillSplitService.Application.Abstractions.Persistence;
using BillSplitService.Application.Abstractions.Services;
using BillSplitService.Application.Models;

namespace BillSplitService.Application.Features.Authentication.Logout;

public sealed class LogoutHandler(
    IAuthenticationRepository authenticationRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<bool>> HandleAsync(
        Guid memberId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await authenticationRepository.GetSessionForUpdateAsync(
            sessionId,
            memberId,
            cancellationToken);
        if (session is not null)
        {
            session.Revoke(clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
