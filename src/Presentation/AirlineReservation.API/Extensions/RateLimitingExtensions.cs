using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using AirlineReservation.Application.Common.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace AirlineReservation.API.Extensions;

/// <summary>
/// Configures built-in ASP.NET Core rate limiting policies (login, PNR lookup, contact form,
/// registration, seat holds, AI chat, reviews).
/// Only endpoints marked with [EnableRateLimiting] are limited.
/// </summary>
public static class RateLimitingExtensions
{
    public const string LoginPolicy = "login";
    public const string PnrLookupPolicy = "pnr-lookup";
    public const string ContactPolicy = "contact";
    public const string RegisterPolicy = "register";
    public const string SeatHoldPolicy = "seat-hold";
    public const string AiChatPolicy = "ai-chat";
    public const string ReviewPolicy = "review";

    private const string DefaultRejectionMessage = "Too many login attempts. Please try again later.";
    private const string ContactRejectionMessage = "Çox sayda mesaj göndərildi. Zəhmət olmasa bir dəqiqə sonra yenidən cəhd edin.";

    /// <summary>
    /// Newer policies: configuration section, defaults, partition and rejection message.
    /// Register and AI chat are anonymous (per IP); holds and reviews need a signed-in user (per user id).
    /// </summary>
    private static readonly (string Policy, string Section, int PermitLimit, int WindowSeconds, bool PerUser, string Message)[] AbuseGuardPolicies =
    [
        (RegisterPolicy, "Register", 10, 3600, false,
            "Bu ünvandan çox sayda qeydiyyat edildi. Zəhmət olmasa bir az sonra yenidən cəhd edin."),
        (SeatHoldPolicy, "SeatHold", 10, 60, true,
            "Oturacaq saxlama sorğuları çox tez-tez göndərilir. Zəhmət olmasa bir dəqiqə sonra yenidən cəhd edin."),
        (AiChatPolicy, "AiChat", 20, 60, false,
            "Asistentə çox sayda sual göndərildi. Zəhmət olmasa bir dəqiqə sonra yenidən cəhd edin."),
        (ReviewPolicy, "Review", 5, 3600, true,
            "Çox sayda rəy göndərildi. Zəhmət olmasa bir az sonra yenidən cəhd edin.")
    ];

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

                foreach (var guard in AbuseGuardPolicies)
                {
                    int limit = configuration.GetValue<int?>($"RateLimiting:{guard.Section}:PermitLimit") ?? guard.PermitLimit;
                    int window = configuration.GetValue<int?>($"RateLimiting:{guard.Section}:WindowSeconds") ?? guard.WindowSeconds;

                    if (limit <= 0) limit = guard.PermitLimit;
                    if (window <= 0) window = guard.WindowSeconds;

                    bool perUser = guard.PerUser;
                    options.AddPolicy(guard.Policy, httpContext =>
                        RateLimitPartition.GetFixedWindowLimiter(
                            perUser ? UserOrIpPartitionKey(httpContext) : IpPartitionKey(httpContext),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = limit,
                                Window = TimeSpan.FromSeconds(window),
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                                QueueLimit = 0,
                                AutoReplenishment = true
                            }));
                }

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

                    var message = policyName == ContactPolicy
                        ? ContactRejectionMessage
                        : AbuseGuardPolicies.FirstOrDefault(g => g.Policy == policyName).Message ?? DefaultRejectionMessage;

                    var response = ApiResponse.FailureResult(
                        message,
                        statusCode: StatusCodes.Status429TooManyRequests,
                        code: ApiCodes.RateLimited);

                    await context.HttpContext.Response.WriteAsync(
                        JsonSerializer.Serialize(response, JsonOptions),
                        cancellationToken);
                };
            });

        return services;
    }

    private static string IpPartitionKey(HttpContext httpContext) =>
        "ip:" + (httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    /// <summary>Signed-in callers are limited per account (so one user cannot dodge it by switching IPs); others per IP.</summary>
    private static string UserOrIpPartitionKey(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                     ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

        return string.IsNullOrEmpty(userId) ? IpPartitionKey(httpContext) : "user:" + userId;
    }
}
