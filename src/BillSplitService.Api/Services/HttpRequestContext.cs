using BillSplitService.Application.Abstractions.Services;

namespace BillSplitService.Api.Services;

public sealed class HttpRequestContext(IHttpContextAccessor httpContextAccessor) : IRequestContext
{
    private HttpContext? HttpContext => httpContextAccessor.HttpContext;

    public string? TraceId => HttpContext?.TraceIdentifier;
    public string? IpAddress => HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => HttpContext?.Request.Headers.UserAgent.ToString();
}
