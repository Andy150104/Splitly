using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Infrastructure.Services;

internal sealed class NullRequestContext : IRequestContext
{
    public string? TraceId => null;
    public string? IpAddress => null;
    public string? UserAgent => null;
}
