using System.Text.Json;
using System.Threading.RateLimiting;
using AirlineReservation.Application.Common.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace AirlineReservation.API.Extensions;

/// <summary>
/// Configures built-in ASP.NET Core rate limiting policies (login, PNR lookup, contact form).
/// Only endpoints marked with [EnableRateLimiting] are limited.
/// </summary>
public static class RateLimitingExtensions
{
    public const string LoginPolicy = "login";
    public const string PnrLookupPolicy = "pnr-lookup";
    public const string ContactPolicy = "contact";

    private const string DefaultRejectionMessage = "Too many login attempts. Please try again later.";
    private const string ContactRejectionMessage = "Çox sayda mesaj göndərildi. Zəhmət olmasa bir dəqiqə sonra yenidən cəhd edin.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static IServiceCollection AddLoginRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter();

        // Bind configuration via AddOptions<RateLimiterOptions> so test host overrides apply cleanly
        services.AddOptions<RateLimiterOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                int permitLimit = configuration.GetValue<int?>("RateLimiting:Login:PermitLimit") ?? 5;
                int windowSeconds = configuration.GetValue<int?>("RateLimiting:Login:WindowSeconds") ?? 60;

                if (permitLimit <= 0) permitLimit = 5;
                if (windowSeconds <= 0) windowSeconds = 60;

                int contactPermitLimit = configuration.GetValue<int?>("RateLimiting:Contact:PermitLimit") ?? 5;
                int contactWindowSeconds = configuration.GetValue<int?>("RateLimiting:Contact:WindowSeconds") ?? 60;

                if (contactPermitLimit <= 0) contactPermitLimit = 5;
                if (contactWindowSeconds <= 0) contactWindowSeconds = 60;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(LoginPolicy, httpContext =>
                {
                    var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromSeconds(windowSeconds),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                options.AddPolicy(PnrLookupPolicy, httpContext =>
                {
                    var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 15,
                            Window = TimeSpan.FromMinutes(1),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                // Public contact form: per client IP, 5 requests per minute by default.
                options.AddPolicy(ContactPolicy, httpContext =>
                {
                    var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = contactPermitLimit,
                            Window = TimeSpan.FromSeconds(contactWindowSeconds),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.ContentType = "application/json";

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                    }

                    var policyName = context.HttpContext.GetEndpoint()?
                        .Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

                    var response = ApiResponse.FailureResult(
                        policyName == ContactPolicy ? ContactRejectionMessage : DefaultRejectionMessage,
                        statusCode: StatusCodes.Status429TooManyRequests);

                    await context.HttpContext.Response.WriteAsync(
                        JsonSerializer.Serialize(response, JsonOptions),
                        cancellationToken);
                };
            });

        return services;
    }
}
