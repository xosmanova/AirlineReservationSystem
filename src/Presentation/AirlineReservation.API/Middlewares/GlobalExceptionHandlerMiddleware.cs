using System.Net;
using System.Text.Json;
using AirlineReservation.API.Extensions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Models;

namespace AirlineReservation.API.Middlewares;

/// <summary>
/// Global exception handling middleware converting unhandled exceptions
/// into standardized ApiResponse error responses.
/// Expected client errors (4xx) are logged as Warning without a stack trace;
/// server and upstream failures (5xx) stay Error with the exception.
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    /// <summary>Non-standard status (nginx convention) for a request the client aborted.</summary>
    public const int ClientClosedRequestStatusCode = 499;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

    public GlobalExceptionHandlerMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away: not a server failure, and nobody is left to read a body
            _logger.LogInformation(
                "Request aborted by the client: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = ClientClosedRequestStatusCode;
            }
        }
        catch (Exception ex)
        {
            var (statusCode, response) = MapException(ex);
            Log(context, ex, statusCode);

            if (context.Response.HasStarted)
            {
                // Headers are already sent; the response cannot be replaced
                throw;
            }

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
        }
    }

    private void Log(HttpContext context, Exception exception, int statusCode)
    {
        if (statusCode < 500)
        {
            // Expected outcome of a bad or conflicting request (wrong password, seat taken, not found...)
            _logger.LogWarning(
                "{StatusCode} {ExceptionType} on {Method} {Path}: {Message}",
                statusCode,
                exception.GetType().Name,
                context.Request.Method,
                context.Request.Path,
                // Messages can name a passenger or echo an e-mail: log the thrower's log-safe text, else a masked copy
                (exception as AppException)?.LogMessage ?? LogSanitizer.Mask(exception.Message));
            return;
        }

        _logger.LogError(
            exception,
            "{StatusCode} {ExceptionType} on {Method} {Path}",
            statusCode,
            exception.GetType().Name,
            context.Request.Method,
            context.Request.Path);
    }

    /// <summary>Maps an exception to its HTTP status and response body.</summary>
    public static (int StatusCode, ApiResponse Response) MapException(Exception exception)
    {
        var statusCode = exception switch
        {
            NotFoundException or KeyNotFoundException => HttpStatusCode.NotFound,
            UnauthorizedException => HttpStatusCode.Unauthorized,
            ForbiddenException => HttpStatusCode.Forbidden,
            AppValidationException or BadRequestException => HttpStatusCode.BadRequest,
            ConflictException or UniqueConstraintViolationException => HttpStatusCode.Conflict,
            AccountLockedException => HttpStatusCode.TooManyRequests,
            BadGatewayException => HttpStatusCode.BadGateway,
            _ => HttpStatusCode.InternalServerError
        };

        var code = (int)statusCode;
        var response = exception switch
        {
            // Same shape as model binding errors, with the failing field names kept
            AppValidationException validationEx => ValidationResponseExtensions.FromFieldErrors(validationEx.Errors),

            // Internal details never reach the client
            _ when statusCode == HttpStatusCode.InternalServerError => ApiResponse.FailureResult(
                "An internal server error occurred. Please try again later.",
                statusCode: code),

            _ => ApiResponse.FailureResult(exception.Message, statusCode: code)
        };

        // The thrower's specific code (PRICE_CHANGED, SEAT_TAKEN...), else a generic one for the status
        response.Code = (exception as AppException)?.Code ?? DefaultCode(exception, statusCode);

        return (code, response);
    }

    private static string DefaultCode(Exception exception, HttpStatusCode statusCode) => exception switch
    {
        AppValidationException => ApiCodes.ValidationFailed,
        AccountLockedException => ApiCodes.AccountLocked,
        _ => statusCode switch
        {
            HttpStatusCode.BadRequest => ApiCodes.BadRequest,
            HttpStatusCode.Unauthorized => ApiCodes.Unauthorized,
            HttpStatusCode.Forbidden => ApiCodes.Forbidden,
            HttpStatusCode.NotFound => ApiCodes.NotFound,
            HttpStatusCode.Conflict => ApiCodes.Conflict,
            HttpStatusCode.TooManyRequests => ApiCodes.RateLimited,
            HttpStatusCode.BadGateway => ApiCodes.UpstreamError,
            _ => ApiCodes.InternalError
        }
    };
}
