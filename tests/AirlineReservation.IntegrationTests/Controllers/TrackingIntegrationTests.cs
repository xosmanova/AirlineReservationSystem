using System.Net;
using System.Net.Http.Json;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.IntegrationTests.Fixtures;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class TrackingIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public TrackingIntegrationTests(CustomWebApplicationFactory factory)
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

    [Fact]
    public async Task GetFlightTracking_ExistingFlight_Returns200WithTelemetryAndRoute()
    {
        // Act: Request live telemetry for seeded test flight
        var response = await _client.GetAsync($"/api/v1/tracking/flights/{_factory.TestFlight1Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<FlightTrackingDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);

        var data = result.Data;
        Assert.Equal(_factory.TestFlight1Id, data.FlightId);
        Assert.NotEmpty(data.FlightNumber);
        Assert.NotEmpty(data.DepartureAirportCode);
        Assert.NotEmpty(data.ArrivalAirportCode);

        // Verify spherical coordinate telemetry
        Assert.NotEqual(0.0, data.DepartureLatitude);
        Assert.NotEqual(0.0, data.DepartureLongitude);
        Assert.NotEqual(0.0, data.ArrivalLatitude);
        Assert.NotEqual(0.0, data.ArrivalLongitude);
        Assert.NotEqual(0.0, data.CurrentLatitude);
        Assert.NotEqual(0.0, data.CurrentLongitude);

        Assert.InRange(data.Bearing, 0.0, 360.0);
        Assert.InRange(data.ProgressPercentage, 0.0, 100.0);
        Assert.True(data.TotalDistanceKm > 0.0);
        Assert.NotEmpty(data.RouteCoordinates);
        Assert.True(data.RouteCoordinates.Count >= 20);
    }

    [Fact]
    public async Task GetFlightTracking_NonExistentFlight_Returns404NotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/tracking/flights/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
        Assert.NotNull(result);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task GetFlightTracking_AnonymousAccess_PermittedWithoutAuthorizationHeader()
    {
        // Act: Ensure anonymous public access is permitted
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/tracking/flights/{_factory.TestFlight1Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
