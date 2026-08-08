namespace BillSplitService.Application.Abstractions.Services;

public interface IRequestContext
{
    string? TraceId { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
