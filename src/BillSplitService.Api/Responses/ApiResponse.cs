namespace BillSplitService.Api.Responses;

public class ApiResponse<TData>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public TData? Data { get; set; }
    public IReadOnlyCollection<ApiError> Errors { get; set; } = [];
    public string? TraceId { get; set; }

    public static ApiResponse<TData> Ok(TData? data, string? message, string? traceId) =>
        new() { Success = true, Message = message, Data = data, TraceId = traceId };

    public static ApiResponse<TData> Fail(
        string? message,
        IEnumerable<ApiError>? errors,
        string? traceId) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors?.ToArray() ?? [],
            TraceId = traceId
        };
}
