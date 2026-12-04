using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Auth;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

/// <summary>
/// B-10: limits for registration, seat holds, the AI assistant and reviews. Each test runs on its own
/// host with a small limit (the shared fixture raises them so other tests are not throttled).
/// Requests that fail validation still count: the limiter runs before the endpoint.
/// </summary>
public class RateLimitingIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public RateLimitingIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.EnsureDatabaseCreatedAsync();
        await _factory.ClearTestDataAsync();
        await _factory.SeedTestDataAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private WebApplicationFactory<Program> CreateLimitedFactory(string section, int permitLimit) =>
        _factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [$"RateLimiting:{section}:PermitLimit"] = permitLimit.ToString(),
                    [$"RateLimiting:{section}:WindowSeconds"] = "60"
                })));

    private static async Task<HttpClient> RegisterCustomerAsync(WebApplicationFactory<Program> factory)
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequestDto($"rl-{Guid.NewGuid():N}@airline.test", $"TestAuth!{Guid.NewGuid():N}aA1", "Rate", "Limit"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.Data!.AccessToken);
        return client;
    }

    private static async Task AssertRejectedAsync(HttpResponseMessage response, string expectedMessagePart)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.Contains("Retry-After"));
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.Equal(429, payload!.StatusCode);
        Assert.Equal(ApiCodes.RateLimited, payload.Code);
        Assert.Contains(expectedMessagePart, payload.Message);
        Assert.DoesNotContain("login", payload.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_PerIp_ThirdRequestReturns429_LoginUnaffected()
    {
        using var factory = CreateLimitedFactory("Register", 2);
        using var client = factory.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            var ok = await client.PostAsJsonAsync("/api/v1/auth/register",
                new RegisterRequestDto($"rl-{Guid.NewGuid():N}@airline.test", $"TestAuth!{Guid.NewGuid():N}aA1", "Rate", "Limit"));
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequestDto($"rl-{Guid.NewGuid():N}@airline.test", $"TestAuth!{Guid.NewGuid():N}aA1", "Rate", "Limit"));
        await AssertRejectedAsync(rejected, "qeydiyyat");

        // The login limit is a separate policy
        var login = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = CustomWebApplicationFactory.TestAdminEmail, password = _factory.TestAdminCredential });
        Assert.NotEqual(HttpStatusCode.TooManyRequests, login.StatusCode);
    }

    [Fact]
    public async Task AiChat_PerIp_ThirdRequestReturns429()
    {
        using var factory = CreateLimitedFactory("AiChat", 2);
        using var client = factory.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            var ok = await client.PostAsJsonAsync("/api/v1/ai/chat", new { message = "Baqaj qaydaları nədir?", language = "az" });
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        var rejected = await client.PostAsJsonAsync("/api/v1/ai/chat", new { message = "Baqaj qaydaları nədir?", language = "az" });
        await AssertRejectedAsync(rejected, "Asistent");
    }

    [Fact]
    public async Task SeatHolds_PerUser_LimitedAccountGets429_OtherAccountOnSameIpDoesNot()
    {
        using var factory = CreateLimitedFactory("SeatHold", 2);
        using var userA = await RegisterCustomerAsync(factory);
        using var userB = await RegisterCustomerAsync(factory);
        var url = $"/api/v1/flights/{_factory.TestFlight2DelayedId}/holds";

        // Empty seat lists fail validation (400) but still count against the limit
        for (var i = 0; i < 2; i++)
        {
            var counted = await userA.PostAsJsonAsync(url, new { seatIds = Array.Empty<int>() });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, counted.StatusCode);
        }

        await AssertRejectedAsync(await userA.PostAsJsonAsync(url, new { seatIds = Array.Empty<int>() }), "saxlama");

        var other = await userB.PostAsJsonAsync(url, new { seatIds = Array.Empty<int>() });
        Assert.NotEqual(HttpStatusCode.TooManyRequests, other.StatusCode);
    }

    [Fact]
    public async Task Reviews_PerUser_LimitedAccountGets429_OtherAccountOnSameIpDoesNot()
    {
        using var factory = CreateLimitedFactory("Review", 2);
        using var userA = await RegisterCustomerAsync(factory);
        using var userB = await RegisterCustomerAsync(factory);

        for (var i = 0; i < 2; i++)
        {
            var counted = await userA.PostAsJsonAsync("/api/v1/reviews", new { });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, counted.StatusCode);
        }

        await AssertRejectedAsync(await userA.PostAsJsonAsync("/api/v1/reviews", new { }), "rəy");

        var other = await userB.PostAsJsonAsync("/api/v1/reviews", new { });
        Assert.NotEqual(HttpStatusCode.TooManyRequests, other.StatusCode);
    }

    [Theory]
    [InlineData(501, "az", HttpStatusCode.BadRequest)]
    [InlineData(500, "az", HttpStatusCode.OK)]
    [InlineData(10, "fr", HttpStatusCode.BadRequest)]
    [InlineData(10, "EN", HttpStatusCode.OK)]
    [InlineData(0, "az", HttpStatusCode.BadRequest)]
    public async Task AiChat_ValidatesMessageLengthAndLanguage(int length, string language, HttpStatusCode expected)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/ai/chat", new { message = new string('a', length), language });

        Assert.Equal(expected, response.StatusCode);
    }
}
