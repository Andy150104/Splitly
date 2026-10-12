namespace BillSplitService.Application.Models;

public enum ResultErrorType
{
    Validation = 1,
    NotFound = 2,
    Forbidden = 3,
    Conflict = 4,
    TooManyRequests = 5,
    ServiceUnavailable = 6
}

public sealed record Result<T>
{
    private Result(bool isSuccess, T? value, ResultErrorType? errorType, string? errorCode, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorType = errorType;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }
    public T? Value { get; }
    public ResultErrorType? ErrorType { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    public static Result<T> Success(T value) => new(true, value, null, null, null);

    public static Result<T> Failure(ResultErrorType type, string code, string message) =>
        new(false, default, type, code, message);
}
