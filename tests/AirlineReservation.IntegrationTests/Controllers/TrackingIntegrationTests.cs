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

    [Fact]
    public async Task TrackableFlights_Anonymous_ReturnsOnlyFlightsInTheTimeWindow_SortedByDeparture()
    {
        // 07:00Z: window is departure <= 10:00Z and arrival >= 06:30Z.
        // Seeded GYD->IST departures: J2-101 08:00, J2-104..J2-115 every 10 min from 08:40,
        // J2-102 10:00 (Delayed), J2-103 12:00 (Cancelled)
        _factory.Clock.SetUtcNow(new DateTimeOffset(2026, 11, 10, 7, 0, 0, TimeSpan.Zero));

        var response = await _client.GetAsync("/api/v1/tracking/flights");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var flights = (await response.Content.ReadFromJsonAsync<ApiResponse<List<TrackableFlightDto>>>())!.Data!;

        var numbers = flights.Select(f => f.FlightNumber).ToList();
        Assert.Equal(11, flights.Count); // J2-101, J2-104..J2-112, J2-102
        Assert.Contains("J2-101", numbers);
        Assert.Contains("J2-102", numbers); // departs exactly at the window edge
        Assert.DoesNotContain("J2-103", numbers); // cancelled
        Assert.DoesNotContain("J2-113", numbers); // departs 10:10, outside the window
        Assert.Equal(flights.OrderBy(f => f.DepartureTimeUtc).ThenBy(f => f.Id).Select(f => f.Id), flights.Select(f => f.Id));

        var first = flights[0];
        Assert.Equal(_factory.TestFlight1Id, first.Id);
        Assert.Equal("GYD", first.DepartureAirportCode);
        Assert.Equal("IST", first.ArrivalAirportCode);
        Assert.Equal(new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc), first.DepartureTimeUtc);
    }

    [Fact]
    public async Task TrackableFlights_ExposeOnlySelectorFields()
    {
        _factory.Clock.SetUtcNow(new DateTimeOffset(2026, 11, 10, 7, 0, 0, TimeSpan.Zero));

        var response = await _client.GetAsync("/api/v1/tracking/flights");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement.GetProperty("data")[0];
        var fields = item.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(
            ["arrivalAirportCode", "arrivalTimeUtc", "departureAirportCode", "departureTimeUtc", "flightNumber", "id"],
            fields);
    }

    [Fact]
    public async Task TrackableFlights_IncludeFlightId_KeepsALinkedFlightOutsideTheWindow()
    {
        // 00:00Z: nothing departs within 3 hours
        var withoutInclude = await _client.GetFromJsonAsync<ApiResponse<List<TrackableFlightDto>>>("/api/v1/tracking/flights");
        Assert.Empty(withoutInclude!.Data!);

        // A flight opened by link stays in the list, even a cancelled one
        var withInclude = await _client.GetFromJsonAsync<ApiResponse<List<TrackableFlightDto>>>(
            $"/api/v1/tracking/flights?includeFlightId={_factory.TestFlight3CancelledId}");
        Assert.Equal(_factory.TestFlight3CancelledId, Assert.Single(withInclude!.Data!).Id);

        // An unknown id adds nothing
        var unknown = await _client.GetFromJsonAsync<ApiResponse<List<TrackableFlightDto>>>("/api/v1/tracking/flights?includeFlightId=999999");
        Assert.Empty(unknown!.Data!);
    }
}
