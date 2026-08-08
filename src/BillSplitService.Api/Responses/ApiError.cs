namespace BillSplitService.Api.Responses;

public sealed record ApiError(string Code, string? Field, string? Message);
