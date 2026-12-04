using System.Text.Json;
using AirlineReservation.API.Middlewares;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.IntegrationTests.Middlewares;

/// <summary>
/// B-05: expected 4xx outcomes are Warning without a stack trace; 5xx stays Error with the exception.
/// </summary>
public class GlobalExceptionHandlerMiddlewareTests
{
    private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    private sealed class CapturingLogger : ILogger<GlobalExceptionHandlerMiddleware>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
    }

    private static async Task<(HttpContext Context, CapturingLogger Logger)> RunAsync(Exception toThrow, CancellationToken requestAborted = default)
    {
        var logger = new CapturingLogger();
        var middleware = new GlobalExceptionHandlerMiddleware(_ => throw toThrow, logger);
        var context = new DefaultHttpContext { RequestAborted = requestAborted };
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/test";
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);
        return (context, logger);
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return (await JsonDocument.ParseAsync(context.Response.Body)).RootElement.Clone();
    }

    public static TheoryData<Exception, int> ClientErrors => new()
    {
        { new BadRequestException("bad"), 400 },
        { new AppValidationException(new Dictionary<string, string[]> { ["Email"] = ["required"] }), 400 },
        { new UnauthorizedException("Invalid email or password."), 401 },
        { new ForbiddenException("no"), 403 },
        { new NotFoundException("missing"), 404 },
        { new KeyNotFoundException("missing"), 404 },
        { new ConflictException("Seat already taken."), 409 },
        { new UniqueConstraintViolationException("duplicate"), 409 },
        { new AccountLockedException("locked"), 429 }
    };

    [Theory]
    [MemberData(nameof(ClientErrors))]
    public async Task ClientErrors_AreLoggedAsWarning_WithoutStackTrace(Exception exception, int expectedStatus)
    {
        var (context, logger) = await RunAsync(exception);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Null(entry.Exception);
        Assert.Contains(exception.GetType().Name, entry.Message);
        Assert.Contains(expectedStatus.ToString(), entry.Message);
        Assert.Contains("POST /api/v1/test", entry.Message);

        var body = await ReadBodyAsync(context);
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal(expectedStatus, body.GetProperty("statusCode").GetInt32());
    }

    [Fact]
    public async Task UnexpectedException_IsLoggedAsError_WithTheException_AndHidesItsMessage()
    {
        var exception = new InvalidOperationException("connection string leaked here");

        var (context, logger) = await RunAsync(exception);

        Assert.Equal(500, context.Response.StatusCode);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);

        var body = await ReadBodyAsync(context);
        Assert.DoesNotContain("leaked", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task BadGateway_IsLoggedAsError_WithTheException()
    {
        var exception = new BadGatewayException("Payment gateway timed out.");

        var (context, logger) = await RunAsync(exception);

        Assert.Equal(502, context.Response.StatusCode);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
    }

    [Fact]
    public async Task ClientAbortedRequest_IsInformation_With499_AndNoBody()
    {
        using var aborted = new CancellationTokenSource();
        aborted.Cancel();

        var (context, logger) = await RunAsync(new OperationCanceledException(aborted.Token), aborted.Token);

        Assert.Equal(GlobalExceptionHandlerMiddleware.ClientClosedRequestStatusCode, context.Response.StatusCode);
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Entries).Level);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task CancellationWithoutClientAbort_IsStillAServerError()
    {
        // e.g. an internal timeout: the client is still waiting
        var (context, logger) = await RunAsync(new OperationCanceledException());

        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal(LogLevel.Error, Assert.Single(logger.Entries).Level);
    }

    public static TheoryData<Exception, string> DefaultCodes => new()
    {
        { new BadRequestException("bad"), ApiCodes.BadRequest },
        { new AppValidationException("Email", "required"), ApiCodes.ValidationFailed },
        { new UnauthorizedException("no"), ApiCodes.Unauthorized },
        { new ForbiddenException("no"), ApiCodes.Forbidden },
        { new NotFoundException("missing"), ApiCodes.NotFound },
        { new KeyNotFoundException("missing"), ApiCodes.NotFound },
        { new ConflictException("taken"), ApiCodes.Conflict },
        { new AccountLockedException("locked"), ApiCodes.AccountLocked },
        { new BadGatewayException("gateway"), ApiCodes.UpstreamError },
        { new InvalidOperationException("boom"), ApiCodes.InternalError }
    };

    [Theory]
    [MemberData(nameof(DefaultCodes))]
    public async Task ResponseCarriesAGenericCode_WhenTheThrowerGaveNone(Exception exception, string expectedCode)
    {
        var (context, _) = await RunAsync(exception);

        Assert.Equal(expectedCode, (await ReadBodyAsync(context)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task ResponseCarriesTheThrowersCode_AndKeepsTheMessage()
    {
        var exception = new ConflictException("PriceChanged: The flight price has changed.") { Code = ApiCodes.PriceChanged };

        var (context, _) = await RunAsync(exception);

        var body = await ReadBodyAsync(context);
        Assert.Equal(409, context.Response.StatusCode);
        Assert.Equal("PRICE_CHANGED", body.GetProperty("code").GetString());
        Assert.Equal("PriceChanged: The flight price has changed.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task WarningLog_MasksPersonalDataInTheMessage_ButTheResponseKeepsIt()
    {
        const string message = "User ali.aliyev@example.com (+994 50 123 45 67, passport C12345678) already exists.";
        var (context, logger) = await RunAsync(new ConflictException(message));

        var logged = Assert.Single(logger.Entries).Message;
        Assert.DoesNotContain("ali.aliyev@example.com", logged);
        Assert.DoesNotContain("123 45 67", logged);
        Assert.DoesNotContain("C12345678", logged);
        Assert.Contains("a***@example.com", logged);

        // The user still sees the full text
        Assert.Equal(message, (await ReadBodyAsync(context)).GetProperty("message").GetString());
    }

    [Fact]
    public async Task WarningLog_PrefersTheThrowersLogSafeMessage()
    {
        var exception = new ConflictException("Ali Aliyev üçün aktiv bilet var (J2-101).")
        {
            Code = ApiCodes.PassportConflict,
            LogMessage = "Passenger 1: document already has an active ticket (J2-101)."
        };

        var (context, logger) = await RunAsync(exception);

        var logged = Assert.Single(logger.Entries).Message;
        Assert.DoesNotContain("Ali Aliyev", logged);
        Assert.Contains("Passenger 1", logged);
        Assert.Contains("Ali Aliyev", (await ReadBodyAsync(context)).GetProperty("message").GetString());
    }
}
