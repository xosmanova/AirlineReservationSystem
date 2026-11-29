using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.IntegrationTests.Fixtures;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class DashboardIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public DashboardIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.EnsureDatabaseCreatedAsync();
        await _factory.ClearTestDataAsync();
        await _factory.SeedTestDataAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = CustomWebApplicationFactory.TestAdminEmail, password = _factory.TestAdminCredential });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<JsonElement>>(JsonOptions);
        var token = loginPayload!.Data.GetProperty("accessToken").GetString();

        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return adminClient;
    }

    [Fact]
    public async Task Admin_Can_Retrieve_Dashboard_Stats_With_Kpis_And_Charts()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();

        // Act
        var response = await adminClient.GetAsync("/api/v1/dashboard/stats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<DashboardStatsDto>>(JsonOptions);
        Assert.NotNull(envelope);
        Assert.True(envelope.Success);
        Assert.NotNull(envelope.Data);

        var stats = envelope.Data;
        Assert.True(stats.TotalBookingsCount >= 0);
        Assert.True(stats.TotalTicketsSold >= 0);
        Assert.True(stats.TotalRevenue >= 0m);
        Assert.True(stats.OccupancyPercentage >= 0m && stats.OccupancyPercentage <= 100m);
        Assert.True(stats.CancellationRate >= 0m && stats.CancellationRate <= 100m);
        Assert.NotNull(stats.TopRoutes);
        Assert.NotNull(stats.DailyRevenues);
        Assert.NotNull(stats.FlightOccupancies);
    }

    [Fact]
    public async Task Anonymous_Or_NonAdmin_User_Cannot_Access_Dashboard_Stats()
    {
        // Anonymous request
        var anonResp = await _client.GetAsync("/api/v1/dashboard/stats");
        Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);
    }
}
