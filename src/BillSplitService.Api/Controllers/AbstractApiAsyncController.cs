using BillSplitService.Api.Responses;
using BillSplitService.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace BillSplitService.Api.Controllers;

[ApiController]
public abstract class AbstractApiAsyncController : ControllerBase
{
    private const string ValidationMessage = "One or more errors occurred.";

    protected async Task<ActionResult<ApiResponse<TData>>> HandleRequestAsync<TData>(
        Func<CancellationToken, Task<TData>> executeCoreAsync,
        CancellationToken cancellationToken = default)
    {
        var response = await ExecuteTemplateAsync(executeCoreAsync, cancellationToken);
        return response.Success ? Ok(response) : BadRequest(response);
    }

    protected async Task<ActionResult<ApiResponse<TData>>> HandleResultAsync<TData>(
        Func<CancellationToken, Task<Result<TData>>> executeCoreAsync,
        CancellationToken cancellationToken = default,
        int successStatusCode = StatusCodes.Status200OK)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var validationErrors = GetModelStateErrors();
        if (validationErrors.Count > 0)
        {
            return BadRequest(CreateFailureResponse<TData>(ValidationMessage, validationErrors));
        }

        Result<TData> result = await executeCoreAsync(cancellationToken);
        if (result.IsSuccess)
        {
            var response = CreateSuccessResponse(result.Value);
            return StatusCode(successStatusCode, response);
        }

        var failure = CreateFailureResponse<TData>(
            result.ErrorMessage,
            [new ApiError(result.ErrorCode ?? "RequestFailed", null, result.ErrorMessage)]);
        int statusCode = result.ErrorType switch
        {
            ResultErrorType.NotFound => StatusCodes.Status404NotFound,
            ResultErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ResultErrorType.Conflict => StatusCodes.Status409Conflict,
            ResultErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ResultErrorType.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest
        };
        return StatusCode(statusCode, failure);
    }

    protected async Task<ActionResult<ApiResponse<TData>>> HandleRequestAsync<TRequest, TData>(
        TRequest request,
        Func<TRequest, CancellationToken, Task<TData>> executeCoreAsync,
        CancellationToken cancellationToken = default)
    {
        return await HandleRequestAsync(
            token => executeCoreAsync(request, token),
            cancellationToken);
    }

    private async Task<ApiResponse<TData>> ExecuteTemplateAsync<TData>(
        Func<CancellationToken, Task<TData>> executeCoreAsync,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var validationErrors = GetModelStateErrors();
        if (validationErrors.Count > 0)
        {
            return CreateFailureResponse<TData>(ValidationMessage, validationErrors);
        }

        var data = await executeCoreAsync(cancellationToken);
        return CreateSuccessResponse(data);
    }

    protected virtual ApiResponse<TData> CreateSuccessResponse<TData>(
        TData? data,
        string? message = "Success")
    {
        return ApiResponse<TData>.Ok(data, message, HttpContext.TraceIdentifier);
    }

    protected virtual ApiResponse<TData> CreateFailureResponse<TData>(
        string? message,
        IEnumerable<ApiError>? errors = null)
    {
        return ApiResponse<TData>.Fail(message, errors, HttpContext.TraceIdentifier);
    }

    private IReadOnlyCollection<ApiError> GetModelStateErrors()
    {
        if (ModelState.IsValid)
        {
            return [];
        }

        return ModelState
            .Where(modelState => modelState.Value?.Errors.Count > 0)
            .SelectMany(modelState => modelState.Value!.Errors.Select(error =>
                new ApiError(
                    "ValidationError",
                    modelState.Key,
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? error.Exception?.Message
                        : error.ErrorMessage)))
            .ToArray();
    }
}

public abstract class AbstractApiAsyncController<TRequest, TResponse, TData> : AbstractApiAsyncController
    where TResponse : ApiResponse<TData>, new()
{
    private const string ValidationMessage = "One or more errors occurred.";

    protected abstract Task<TResponse> ExecuteCoreAsync(
        TRequest request,
        CancellationToken cancellationToken = default);

    protected internal virtual TResponse ValidateRequest(
        TRequest request,
        IReadOnlyCollection<ApiError> validationErrors)
    {
        return validationErrors.Count == 0
            ? CreateSuccessResponse(default)
            : CreateFailureResponse(ValidationMessage, validationErrors);
    }

    protected async Task<ActionResult<TResponse>> HandleRequestAsync(
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await ExecuteTemplateAsync(request, cancellationToken);

        return response.Success
            ? Ok(response)
            : StatusCode(StatusCodes.Status400BadRequest, response);
    }

    protected async Task<TResponse> ExecuteTemplateAsync(
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var validationErrors = GetGenericModelStateErrors();
        var response = ValidateRequest(request, validationErrors);

        if (!response.Success)
        {
            return response;
        }

        return await ExecuteCoreAsync(request, cancellationToken);
    }

    protected virtual TResponse CreateSuccessResponse(TData? data, string? message = "Success")
    {
        return new TResponse
        {
            Success = true,
            Message = message,
            Data = data,
            TraceId = HttpContext.TraceIdentifier
        };
    }

    protected virtual TResponse CreateFailureResponse(
        string? message,
        IEnumerable<ApiError>? errors = null)
    {
        return new TResponse
        {
            Success = false,
            Message = message,
            Errors = errors?.ToArray() ?? [],
            TraceId = HttpContext.TraceIdentifier
        };
    }

    private IReadOnlyCollection<ApiError> GetGenericModelStateErrors()
    {
        if (ModelState.IsValid)
        {
            return [];
        }

        return ModelState
            .Where(modelState => modelState.Value?.Errors.Count > 0)
            .SelectMany(modelState => modelState.Value!.Errors.Select(error =>
                new ApiError(
                    "ValidationError",
                    modelState.Key,
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? error.Exception?.Message
                        : error.ErrorMessage)))
            .ToArray();
    }
}
