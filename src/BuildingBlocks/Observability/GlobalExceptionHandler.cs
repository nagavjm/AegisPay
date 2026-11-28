using AegisPay.BuildingBlocks.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisPay.BuildingBlocks.Observability;

/// <summary>
/// Centralized RFC 9457 ProblemDetails exception handler that prevents internal stack trace leakage.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, errorCode, title) = exception switch
        {
            NotFoundException notFound => (StatusCodes.Status404NotFound, notFound.ErrorCode, "Resource Not Found"),
            DomainException domain => (StatusCodes.Status400BadRequest, domain.ErrorCode, "Domain Validation Failed"),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "REQUEST_CANCELLED", "Request Cancelled"),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception [{ErrorCode}] TraceId={TraceId}", errorCode, httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogWarning("Handled exception [{ErrorCode}] {Message} TraceId={TraceId}", errorCode, exception.Message, httpContext.TraceIdentifier);
        }

        var detail = statusCode == StatusCodes.Status500InternalServerError && !environment.IsDevelopment()
            ? "An internal server error occurred. Please reference the correlationId when contacting support."
            : exception.Message;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["errorCode"] = errorCode,
                ["correlationId"] = httpContext.TraceIdentifier
            }
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
