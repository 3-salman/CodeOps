using LibraryManagement.Api.Middleware;
using LibraryManagement.BuildingBlocks.Results;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToProblemResult(this Error error, HttpContext httpContext)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var title = error.Type switch
        {
            ErrorType.Validation => "Validation failed.",
            ErrorType.Unauthorized => "Authentication required or invalid credentials.",
            ErrorType.Forbidden => "Access forbidden.",
            ErrorType.NotFound => "Resource not found.",
            ErrorType.Conflict => "Resource conflict.",
            _ => "Operation failed."
        };

        ProblemDetails problem = error.FieldErrors is { Count: > 0 }
            ? new ValidationProblemDetails(new Dictionary<string, string[]>(error.FieldErrors))
            : new ProblemDetails();

        problem.Status = statusCode;
        problem.Title = title;
        problem.Detail = error.Message;
        problem.Instance = httpContext.Request.Path;
        problem.Extensions["code"] = error.Code;

        if (httpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var correlationId) &&
            correlationId is not null)
        {
            problem.Extensions["correlationId"] = correlationId.ToString();
        }

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
