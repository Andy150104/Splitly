using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Application.Services;

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
