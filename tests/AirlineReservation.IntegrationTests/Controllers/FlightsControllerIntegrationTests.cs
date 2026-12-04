using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Application.DTOs.Seat;
using System.Linq;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class FlightsControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public FlightsControllerIntegrationTests(CustomWebApplicationFactory factory)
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
    public async Task Flight_WithOneFreeSeat_IsExcluded_WhenSearchingForTwoPassengers()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int flight1Id = _factory.TestFlight1Id;

        // Act: Search for 2 passengers on 2026-11-10 (Baku date)
        var response2p = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=2&pageSize=50");

        Assert.Equal(HttpStatusCode.OK, response2p.StatusCode);
        var result2p = await response2p.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(result2p);
        Assert.NotNull(result2p.Data);

        // Flight 1 has only 1 available seat, so it must be excluded in SQL for 2 passengers
        Assert.DoesNotContain(result2p.Data.Items, f => f.Id == flight1Id);

        // Act: Search for 1 passenger
        var response1p = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=50");

        Assert.Equal(HttpStatusCode.OK, response1p.StatusCode);
        var result1p = await response1p.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(result1p);
        Assert.NotNull(result1p.Data);

        // Flight 1 must be present for 1 passenger with AvailableSeatsCount = 1
        var flight1 = Assert.Single(result1p.Data.Items, f => f.Id == flight1Id);
        Assert.Equal(1, flight1.AvailableSeatsCount);
    }

    [Fact]
    public async Task Pagination_And_TotalCount_AreConsistentAcrossPages()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;

        // Arrange: 14 eligible flights exist in test database for 1 passenger
        // Act: Page 1 with pageSize = 5
        var resPage1 = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&page=1&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, resPage1.StatusCode);
        var page1 = await resPage1.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(page1?.Data);
        Assert.Equal(14, page1.Data.TotalCount);
        Assert.Equal(5, page1.Data.Items.Count);
        Assert.Equal(1, page1.Data.Page);
        Assert.Equal(5, page1.Data.PageSize);
        Assert.True(page1.Data.HasNextPage);
        Assert.False(page1.Data.HasPreviousPage);

        // Act: Page 2 with pageSize = 5
        var resPage2 = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&page=2&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, resPage2.StatusCode);
        var page2 = await resPage2.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(page2?.Data);
        Assert.Equal(14, page2.Data.TotalCount);
        Assert.Equal(5, page2.Data.Items.Count);
        Assert.Equal(2, page2.Data.Page);
        Assert.True(page2.Data.HasNextPage);
        Assert.True(page2.Data.HasPreviousPage);

        // Act: Page 3 with pageSize = 5 (remaining 4 flights)
        var resPage3 = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&page=3&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, resPage3.StatusCode);
        var page3 = await resPage3.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(page3?.Data);
        Assert.Equal(14, page3.Data.TotalCount);
        Assert.Equal(4, page3.Data.Items.Count);
        Assert.Equal(3, page3.Data.Page);
        Assert.False(page3.Data.HasNextPage);
        Assert.True(page3.Data.HasPreviousPage);
    }

    [Fact]
    public async Task DelayedFlight_IsReturnedInSearchResults()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int delayedFlightId = _factory.TestFlight2DelayedId;

        // Act: Search for flights (Flight 2 is Delayed)
        var response = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=50");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(result?.Data);

        var delayedFlight = Assert.Single(result.Data.Items, f => f.Id == delayedFlightId);
        Assert.Equal(FlightStatus.Delayed, delayedFlight.Status);
    }

    [Fact]
    public async Task CancelledFlight_IsNotReturnedInSearchResults()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int cancelledFlightId = _factory.TestFlight3CancelledId;

        // Act: Search for flights (Flight 3 is Cancelled)
        var response = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=50");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        Assert.NotNull(result?.Data);

        Assert.DoesNotContain(result.Data.Items, f => f.Id == cancelledFlightId);
    }

    [Fact]
    public async Task SearchAvailableSeatsCount_Matches_SeatMapAvailableSeatsCount_Exactly()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int flight1Id = _factory.TestFlight1Id;

        // 1. Search endpoint
        var searchResp = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=50");
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        var searchResult = await searchResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        var flightInSearch = Assert.Single(searchResult!.Data!.Items, f => f.Id == flight1Id);

        // 2. SeatMap endpoint
        var seatMapResp = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap");
        Assert.Equal(HttpStatusCode.OK, seatMapResp.StatusCode);
        var seatMapResult = await seatMapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions);
        Assert.NotNull(seatMapResult?.Data);

        // 3. Exact equality between search and seat map
        Assert.Equal(flightInSearch.AvailableSeatsCount, seatMapResult.Data.AvailableSeatsCount);
        int countedFreeSeatsInRows = seatMapResult.Data.Rows.SelectMany(r => r.Seats).Count(s => s.Status == SeatStatus.Available);
        Assert.Equal(flightInSearch.AvailableSeatsCount, countedFreeSeatsInRows);
    }

    [Fact]
    public async Task SeatMap_And_FlightSearch_SerializeEnumsAsStrings_AndOmitSvgMap()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int flight1Id = _factory.TestFlight1Id;

        var seatMapResp = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap");
        Assert.Equal(HttpStatusCode.OK, seatMapResp.StatusCode);
        string seatMapJson = await seatMapResp.Content.ReadAsStringAsync();

        Assert.Contains("\"status\":\"Available\"", seatMapJson);
        Assert.Contains("\"status\":\"Occupied\"", seatMapJson);
        Assert.Contains("\"seatClass\":\"Economy\"", seatMapJson);
        Assert.Contains("\"heldByMe\":false", seatMapJson);
        Assert.DoesNotContain("\"svgMap\"", seatMapJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"isOccupied\"", seatMapJson, StringComparison.OrdinalIgnoreCase);

        var searchResp = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=50");
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        string searchJson = await searchResp.Content.ReadAsStringAsync();

        Assert.Contains("\"status\":\"Scheduled\"", searchJson);
        Assert.Contains("\"status\":\"Delayed\"", searchJson);

        var svgResp = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap/svg");
        Assert.Equal(HttpStatusCode.OK, svgResp.StatusCode);
        Assert.Equal("image/svg+xml", svgResp.Content.Headers.ContentType?.MediaType);
        string svg = await svgResp.Content.ReadAsStringAsync();
        Assert.StartsWith("<svg", svg);
    }

    [Fact]
    public async Task SeatMap_ProjectionQuery_ExcludesCancelledTicketsAndCancelledBookings_InSql()
    {
        int flight1Id = _factory.TestFlight1Id;

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ownerUserId = await context.Users.Select(u => u.Id).FirstAsync();
            var seat1B = await context.Seats.FirstAsync(s => s.SeatNumber == "1B");
            var passengerId = await context.Passengers.Select(p => p.Id).FirstAsync();

            var cancelledBooking = new Booking
            {
                UserId = ownerUserId,
                PnrCode = "CNCL01",
                ContactEmail = "cancel@airline.test",
                ContactPhone = "+994501112233",
                Status = BookingStatus.Cancelled,
                TotalAmount = 150m
            };
            context.Bookings.Add(cancelledBooking);

            var confirmedBooking = new Booking
            {
                UserId = ownerUserId,
                PnrCode = "CONF02",
                ContactEmail = "conf@airline.test",
                ContactPhone = "+994501112244",
                Status = BookingStatus.Confirmed,
                TotalAmount = 150m
            };
            context.Bookings.Add(confirmedBooking);
            await context.SaveChangesAsync();

            // Ticket from a Cancelled booking + Cancelled ticket from a Confirmed booking on Seat 1B
            context.Tickets.AddRange(
                new Ticket
                {
                    TicketNumber = "ET-CNCL-001",
                    FlightId = flight1Id,
                    BookingId = cancelledBooking.Id,
                    PassengerId = passengerId,
                    SeatId = seat1B.Id,
                    Price = 150m,
                    IsCancelled = false
                },
                new Ticket
                {
                    TicketNumber = "ET-CNCL-002",
                    FlightId = flight1Id,
                    BookingId = confirmedBooking.Id,
                    PassengerId = passengerId,
                    SeatId = seat1B.Id,
                    Price = 150m,
                    IsCancelled = true
                });
            await context.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var seatMap = (await response.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions))!.Data!;
        var seat1A = seatMap.Rows.SelectMany(r => r.Seats).Single(s => s.SeatNumber == "1A");
        var seat1BResult = seatMap.Rows.SelectMany(r => r.Seats).Single(s => s.SeatNumber == "1B");

        Assert.Equal(SeatStatus.Occupied, seat1A.Status);
        Assert.Equal(SeatStatus.Available, seat1BResult.Status);
        Assert.Equal(1, seatMap.OccupiedSeatsCount);
        Assert.Equal(1, seatMap.AvailableSeatsCount);
    }

    [Fact]
    public async Task SeatMap_WidebodyBoeing777_Returns343Layout_WithoutColumnI_AndWithExactPricing()
    {
        int b777FlightId;
        var row1Cols = new[] { "A", "B", "D", "G", "J", "K" };
        var row10Cols = new[] { "A", "B", "C", "D", "E", "F", "G", "H", "J", "K" };

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var airlineId = await context.Airlines.Select(a => a.Id).FirstAsync();

            var b777 = new Aircraft
            {
                Model = "Boeing 777-300ER",
                TailNumber = "TEST-B77W-1",
                TotalSeats = 16,
                AirlineId = airlineId
            };
            context.Aircrafts.Add(b777);

            foreach (var col in row1Cols)
            {
                context.Seats.Add(new Seat
                {
                    Aircraft = b777,
                    SeatNumber = $"1{col}",
                    RowNumber = 1,
                    ColumnLetter = col,
                    SeatClass = SeatClass.Business,
                    BasePriceMultiplier = 2.0m,
                    IsWindow = col is "A" or "K",
                    IsAisle = col is "B" or "D" or "G" or "J"
                });
            }

            foreach (var col in row10Cols)
            {
                context.Seats.Add(new Seat
                {
                    Aircraft = b777,
                    SeatNumber = $"10{col}",
                    RowNumber = 10,
                    ColumnLetter = col,
                    SeatClass = SeatClass.Economy,
                    BasePriceMultiplier = 1.0m,
                    IsWindow = col is "A" or "K",
                    IsAisle = col is "C" or "D" or "G" or "H",
                    IsExitRow = true
                });
            }

            var flight = new Flight
            {
                FlightNumber = "J2-777",
                AirlineId = airlineId,
                Aircraft = b777,
                DepartureAirportId = _factory.TestDepartureAirportId,
                ArrivalAirportId = _factory.TestArrivalAirportId,
                // +10 days from FixedTimeProvider (2026-11-10) -> standard demand window
                DepartureTimeUtc = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc),
                ArrivalTimeUtc = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc),
                BasePrice = 200.00m,
                Stops = 0,
                Status = FlightStatus.Scheduled
            };
            context.Flights.Add(flight);
            await context.SaveChangesAsync();
            b777FlightId = flight.Id;
        }

        var response = await _client.GetAsync($"/api/v1/flights/{b777FlightId}/seatmap");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rawJson = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"Available\"", rawJson);
        Assert.Contains("\"seatClass\":\"Business\"", rawJson);
        Assert.Contains("\"seatClass\":\"Economy\"", rawJson);
        Assert.DoesNotContain("\"svgMap\"", rawJson, StringComparison.OrdinalIgnoreCase);

        var seatMap = JsonSerializer.Deserialize<ApiResponse<SeatMapDto>>(rawJson, JsonOptions)!.Data!;
        Assert.Equal(16, seatMap.TotalSeats);

        var allColumns = seatMap.Rows.SelectMany(r => r.Seats).Select(s => s.ColumnLetter).Distinct().ToList();
        Assert.DoesNotContain("I", allColumns);

        var row10 = Assert.Single(seatMap.Rows, r => r.RowNumber == 10);
        Assert.Equal(10, row10.Seats.Count);
        Assert.Equal(row10Cols, row10.Seats.Select(s => s.ColumnLetter).ToArray());

        var allSeats = seatMap.Rows.SelectMany(r => r.Seats).ToDictionary(s => s.SeatNumber);
        Assert.Equal(410.00m, allSeats["1A"].Price);  // 200 * 2.0 + 10
        Assert.Equal(210.00m, allSeats["10A"].Price); // 200 * 1.0 + 10
        Assert.Equal(205.00m, allSeats["10C"].Price); // 200 * 1.0 + 5
        Assert.Equal(200.00m, allSeats["10B"].Price); // 200 * 1.0 + 0
    }

    [Fact]
    public async Task FlightSearch_And_SeatMap_SerializeUtcDateTimeWithTrailingZ()
    {
        int depId = _factory.TestDepartureAirportId;
        int arrId = _factory.TestArrivalAirportId;
        int flight1Id = _factory.TestFlight1Id;

        // 1. Search endpoint
        var searchResp = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={depId}&arrivalAirportId={arrId}&departureDate=2026-11-10&passengersCount=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        string searchJson = await searchResp.Content.ReadAsStringAsync();

        // Must serialize with ISO 8601 trailing Z (e.g., "2026-11-10T08:00:00Z")
        Assert.Matches(@"""departureTimeUtc""\s*:\s*""\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z""", searchJson);
        Assert.Matches(@"""arrivalTimeUtc""\s*:\s*""\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z""", searchJson);

        // 2. Quote endpoint
        var seatMapResp = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap");
        Assert.Equal(HttpStatusCode.OK, seatMapResp.StatusCode);
        var seatMap = (await seatMapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions))!.Data!;
        var freeSeatId = seatMap.Rows.SelectMany(r => r.Seats).First(s => s.Status == SeatStatus.Available).Id;

        var quoteResp = await _client.PostAsJsonAsync("/api/v1/bookings/quote", new BookingQuoteRequestDto(flight1Id, [freeSeatId]));
        Assert.Equal(HttpStatusCode.OK, quoteResp.StatusCode);
        string quoteJson = await quoteResp.Content.ReadAsStringAsync();

        Assert.Matches(@"""departureTimeUtc""\s*:\s*""\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z""", quoteJson);
    }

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
    public async Task GetRoutes_ReturnsGroupedRoutesWithStatistics()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/flights/routes");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<FlightRouteSummaryDto>>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.NotEmpty(result.Data);

        var route = result.Data.FirstOrDefault(r => r.DepartureAirportId == _factory.TestDepartureAirportId && r.ArrivalAirportId == _factory.TestArrivalAirportId);
        Assert.NotNull(route);
        Assert.True(route.FlightCount >= 13);
        Assert.True(route.AveragePrice > 0);
        Assert.Equal("GYD", route.DepartureAirportIata);
        Assert.Equal("IST", route.ArrivalAirportIata);
    }

    [Fact]
    public async Task CreateFlight_WithScheduleConflictOnSameAircraft_Returns409Conflict()
    {
        using var adminClient = await CreateAdminClientAsync();

        // Arrange: find flight 1's aircraft and timings
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var f1 = await context.Flights.AsNoTracking().FirstAsync(f => f.Id == _factory.TestFlight1Id);

        // Conflict payload: same aircraft, overlapping departure/arrival (departs before f1 arrives)
        var conflictPayload = new CreateFlightDto
        {
            FlightNumber = "J2-999",
            AirlineId = f1.AirlineId,
            AircraftId = f1.AircraftId,
            DepartureAirportId = _factory.TestDepartureAirportId,
            ArrivalAirportId = _factory.TestArrivalAirportId,
            DepartureTimeUtc = f1.DepartureTimeUtc.AddMinutes(15),
            ArrivalTimeUtc = f1.ArrivalTimeUtc.AddMinutes(15),
            BasePrice = 200m,
            Stops = 0
        };

        // Act
        var response = await adminClient.PostAsJsonAsync("/api/v1/flights", conflictPayload);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.NotNull(err);
        Assert.False(err.Success);
        Assert.Contains("toqquşması", err.Message);
    }

    private async Task<(int A320Id, int B738Id)> GetAircraftIdsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var a320 = await context.Aircrafts.SingleAsync(a => a.TailNumber == "TEST-A320-1");
        var b738 = await context.Aircrafts.SingleAsync(a => a.TailNumber == "TEST-B738-1");
        return (a320.Id, b738.Id);
    }

    private async Task<int> GetFlightAircraftIdAsync(int flightId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Flights.AsNoTracking().SingleAsync(f => f.Id == flightId)).AircraftId;
    }

    [Fact]
    public async Task UpdateFlight_AircraftChange_WithActiveTicket_Returns409_AndKeepsAircraft()
    {
        // Flight 1 (A320) has an active ticket on seat 1A
        using var adminClient = await CreateAdminClientAsync();
        var (a320Id, b738Id) = await GetAircraftIdsAsync();
        int flightId = _factory.TestFlight1Id;

        var response = await adminClient.PutAsJsonAsync($"/api/v1/flights/{flightId}", new
        {
            aircraftId = b738Id,
            departureTimeUtc = new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Utc),
            arrivalTimeUtc = new DateTime(2026, 11, 12, 11, 0, 0, DateTimeKind.Utc),
            basePrice = 150m
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.Contains("aktiv biletləri var", err!.Message);
        Assert.Equal(a320Id, await GetFlightAircraftIdAsync(flightId));
    }

    [Fact]
    public async Task UpdateFlight_AircraftChange_WithActiveHold_Returns409_ButExpiredHoldDoesNotBlock()
    {
        using var adminClient = await CreateAdminClientAsync();
        var (a320Id, b738Id) = await GetAircraftIdsAsync();
        int flightId = _factory.TestFlight2DelayedId; // B738, no tickets

        // Arrange: one active hold on Flight 2 (only the FKs matter for this check)
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seatId = (await context.Seats.FirstAsync()).Id;
            var userId = (await context.Users.SingleAsync(u => u.Email == "customer@airline.test")).Id;
            var nowUtc = _factory.Clock.GetUtcNow().UtcDateTime;
            context.SeatHolds.Add(new SeatHold
            {
                FlightId = flightId,
                SeatId = seatId,
                UserId = userId,
                CreatedAtUtc = nowUtc,
                ExpiresAtUtc = nowUtc.AddMinutes(10)
            });
            await context.SaveChangesAsync();
        }

        var payload = new
        {
            aircraftId = a320Id,
            departureTimeUtc = new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Utc),
            arrivalTimeUtc = new DateTime(2026, 11, 12, 11, 0, 0, DateTimeKind.Utc),
            basePrice = 200m
        };

        // Act 1: hold still active -> refused
        var blocked = await adminClient.PutAsJsonAsync($"/api/v1/flights/{flightId}", payload);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(b738Id, await GetFlightAircraftIdAsync(flightId));

        // Act 2: once the hold has expired, the swap is allowed
        _factory.Clock.Advance(TimeSpan.FromMinutes(11));
        var allowed = await adminClient.PutAsJsonAsync($"/api/v1/flights/{flightId}", payload);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(a320Id, await GetFlightAircraftIdAsync(flightId));
    }

    [Fact]
    public async Task CancelFlight_WithActiveBookings_CancelsBookingsAndReturns100PercentRefund()
    {
        using var adminClient = await CreateAdminClientAsync();
        int flightId = _factory.TestFlight1Id;

        // Act
        var response = await adminClient.PostAsync($"/api/v1/flights/{flightId}/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<FlightCancellationResultDto>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.Equal(flightId, result.Data.FlightId);
        Assert.True(result.Data.CancelledBookingsCount >= 1);
        Assert.True(result.Data.TotalRefundedAmount > 0);

        // Verify database state: flight is Cancelled, booking is Cancelled with 100% refund, ticket is cancelled
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var flightDb = await context.Flights.FindAsync(flightId);
        Assert.NotNull(flightDb);
        Assert.Equal(FlightStatus.Cancelled, flightDb.Status);

        var tickets = await context.Tickets.Where(t => t.FlightId == flightId).ToListAsync();
        Assert.All(tickets, t => Assert.True(t.IsCancelled));

        var bookings = await context.Bookings.Where(b => tickets.Select(t => t.BookingId).Contains(b.Id)).ToListAsync();
        Assert.All(bookings, b =>
        {
            Assert.Equal(BookingStatus.Cancelled, b.Status);
            Assert.Equal(b.TotalAmount, b.RefundAmount);
        });
    }

    [Fact]
    public async Task StatusCancelled_WithRejectedRefund_MarksPaymentRefundFailed_AndStillCancelsBooking()
    {
        // Arrange: TEST01 (Flight 1) gets a payment whose reference the mock gateway does not know -> reversal is rejected
        int flightId = _factory.TestFlight1Id;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await context.Bookings.SingleAsync(b => b.PnrCode == "TEST01");
            context.Payments.Add(new Payment
            {
                BookingId = booking.Id,
                Amount = booking.TotalAmount,
                Status = PaymentStatus.Success,
                TransactionReference = "UNKNOWN-REF-001"
            });
            await context.SaveChangesAsync();
        }

        using var adminClient = await CreateAdminClientAsync();

        // Act: the status endpoint now runs the same cancellation (with refund) as /cancel
        var response = await adminClient.PostAsJsonAsync($"/api/v1/flights/{flightId}/status", new { status = "Cancelled" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<FlightDto>>(JsonOptions);
        Assert.Contains("geri qaytarıla bilmədi", body!.Message);

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.Bookings.AsNoTracking()
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
            .SingleAsync(b => b.PnrCode == "TEST01");

        Assert.Equal(FlightStatus.Cancelled, (await db.Flights.AsNoTracking().SingleAsync(f => f.Id == flightId)).Status);
        Assert.Equal(BookingStatus.Cancelled, saved.Status);
        Assert.All(saved.Tickets, t => Assert.True(t.IsCancelled)); // seats are freed
        Assert.Equal(PaymentStatus.RefundFailed, saved.Payment!.Status); // never reported as Refunded
    }

    private async Task<FlightStatus> GetStoredStatusAsync(int flightId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await context.Flights.AsNoTracking().SingleAsync(f => f.Id == flightId)).Status;
    }

    private static Task<HttpResponseMessage> SetStatusAsync(HttpClient client, int flightId, FlightStatus status) =>
        client.PostAsJsonAsync($"/api/v1/flights/{flightId}/status", new { status = status.ToString() });

    [Fact]
    public async Task GetFlight_ExposesAllowedNextStatuses_AndCanEditDetails()
    {
        var response = await _client.GetAsync($"/api/v1/flights/{_factory.TestFlight2DelayedId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Read the raw JSON: FlightDto computes these itself, so deserializing would prove nothing about the wire
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        Assert.Equal(
            ["Scheduled", "Boarding", "Cancelled"],
            data.GetProperty("allowedNextStatuses").EnumerateArray().Select(e => e.GetString()));
        Assert.True(data.GetProperty("canEditDetails").GetBoolean());
    }

    [Fact]
    public async Task UpdateStatus_ForbiddenTransition_Returns409_ListsAllowed_AndKeepsStatus()
    {
        using var adminClient = await CreateAdminClientAsync();
        int flightId = _factory.TestFlight1Id; // Scheduled

        var response = await SetStatusAsync(adminClient, flightId, FlightStatus.Landed);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.Contains("İcazə verilən: Delayed, Boarding, Cancelled", err!.Message);
        Assert.Equal(FlightStatus.Scheduled, await GetStoredStatusAsync(flightId));
    }

    [Fact]
    public async Task UpdateStatus_SameStatus_Returns409()
    {
        using var adminClient = await CreateAdminClientAsync();

        var response = await SetStatusAsync(adminClient, _factory.TestFlight2DelayedId, FlightStatus.Delayed);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task StatusLifecycle_DepartedFlight_CannotBeCancelledOrEdited_AndLandedIsFinal()
    {
        using var adminClient = await CreateAdminClientAsync();
        int flightId = _factory.TestFlight2DelayedId;

        // Delayed -> Boarding -> Departed through the real endpoint
        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(adminClient, flightId, FlightStatus.Boarding)).StatusCode);

        // Boarding: aircraft, times and price are locked
        var put = await adminClient.PutAsJsonAsync($"/api/v1/flights/{flightId}", new
        {
            aircraftId = (await GetAircraftIdsAsync()).B738Id,
            departureTimeUtc = new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Utc),
            arrivalTimeUtc = new DateTime(2026, 11, 12, 11, 0, 0, DateTimeKind.Utc),
            basePrice = 1m
        });
        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(adminClient, flightId, FlightStatus.Departed)).StatusCode);

        // Departed: neither cancel endpoint can cancel it
        Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PostAsync($"/api/v1/flights/{flightId}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SetStatusAsync(adminClient, flightId, FlightStatus.Cancelled)).StatusCode);
        Assert.Equal(FlightStatus.Departed, await GetStoredStatusAsync(flightId));

        // Departed -> Landed, then Landed is final
        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(adminClient, flightId, FlightStatus.Landed)).StatusCode);
        var revive = await SetStatusAsync(adminClient, flightId, FlightStatus.Scheduled);
        Assert.Equal(HttpStatusCode.Conflict, revive.StatusCode);
        var err = await revive.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.Contains("son statusdur", err!.Message);
        Assert.Equal(FlightStatus.Landed, await GetStoredStatusAsync(flightId));
    }

    [Fact]
    public async Task CancelFlight_WhenAlreadyCancelled_Returns409Conflict()
    {
        using var adminClient = await CreateAdminClientAsync();
        int cancelledFlightId = _factory.TestFlight3CancelledId;

        // Act
        var response = await adminClient.PostAsync($"/api/v1/flights/{cancelledFlightId}/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.NotNull(err);
        Assert.False(err.Success);
        Assert.Contains("artıq ləğv edilib", err.Message);
    }

    [Fact]
    public async Task GetFlightCateringReport_Anonymous_Returns401Unauthorized()
    {
        var response = await _client.GetAsync($"/api/v1/flights/{_factory.TestFlight1Id}/catering");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetFlightCateringReport_CustomerRole_Returns403Forbidden()
    {
        var email = $"catering-cust-{Guid.NewGuid():N}@airline.test";
        var registerResp = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email, password = $"TestCust!{Guid.NewGuid():N}aA1", firstName = "Nigar", lastName = "Aliyeva" });
        Assert.Equal(HttpStatusCode.Created, registerResp.StatusCode);

        var registerPayload = await registerResp.Content.ReadFromJsonAsync<ApiResponse<JsonElement>>(JsonOptions);
        var token = registerPayload!.Data.GetProperty("accessToken").GetString();

        using var customerClient = _factory.CreateClient();
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await customerClient.GetAsync($"/api/v1/flights/{_factory.TestFlight1Id}/catering");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetFlightCateringReport_AdminRole_Returns200WithGroupedActiveMealsAndExcludesCancelled()
    {
        int flightId = _factory.TestFlight1Id;

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = await context.Bookings.FirstAsync();
            var passenger = await context.Passengers.FirstAsync();
            var freeSeat = await context.Seats.FirstAsync(s => s.SeatNumber == "1B");

            // Add an active Vegetarian+Heavy20 ticket and a cancelled Breakfast ticket on same flight
            var cancelledBooking = new Booking
            {
                UserId = booking.UserId,
                PnrCode = "CNL001",
                ContactEmail = "cancel@test.az",
                ContactPhone = "+994501112233",
                Status = BookingStatus.Cancelled,
                TotalAmount = 200m
            };
            context.Bookings.Add(cancelledBooking);

            context.Tickets.AddRange(
                new Ticket
                {
                    TicketNumber = "ET-CAT-ACTIVE",
                    FlightId = flightId,
                    Booking = booking,
                    Passenger = passenger,
                    Seat = freeSeat,
                    Price = 193m,
                    BaggageOption = "Heavy20",
                    MealOption = "Vegetarian",
                    IsCancelled = false
                },
                new Ticket
                {
                    TicketNumber = "ET-CAT-CANCELLED",
                    FlightId = flightId,
                    Booking = cancelledBooking,
                    Passenger = passenger,
                    Seat = freeSeat,
                    Price = 165m,
                    BaggageOption = "Heavy32",
                    MealOption = "Breakfast",
                    IsCancelled = true
                });

            await context.SaveChangesAsync();
        }

        using var adminClient = await CreateAdminClientAsync();
        var response = await adminClient.GetAsync($"/api/v1/flights/{flightId}/catering");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<FlightCateringReportDto>>(JsonOptions);
        Assert.NotNull(result?.Data);

        // Existing active Standard ticket + active Vegetarian ticket = 2 active passengers (cancelled excluded)
        Assert.Equal(flightId, result.Data.FlightId);
        Assert.Equal(2, result.Data.TotalActivePassengers);
        Assert.Equal(18.00m, result.Data.ExtraMealRevenue);
        Assert.Equal(1, result.Data.Meals.First(m => m.MealOption == "Standard").Count);
        Assert.Equal(0, result.Data.Meals.First(m => m.MealOption == "Breakfast").Count);
        Assert.Equal(1, result.Data.Meals.First(m => m.MealOption == "Vegetarian").Count);
        Assert.Equal(0, result.Data.Meals.First(m => m.MealOption == "Halal").Count);
        Assert.Equal(1, result.Data.Baggage.First(b => b.BaggageOption == "Heavy20").Count);

        // Non-existent flight -> 404
        var notFoundResp = await adminClient.GetAsync("/api/v1/flights/999999/catering");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }

    [Fact]
    public async Task RoutePrices_ReturnsCheapestUpcomingFlightPerDestination_AndSkipsRoutesWithoutFlights()
    {
        var previousNow = _factory.Clock.GetUtcNow();
        _factory.Clock.SetUtcNow(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));
        try
        {
            // GYD -> IST has scheduled flights at 08:00Z (cheapest BasePrice 150, J2-101, 1 free seat);
            // GYD -> SAW has none
            var response = await _client.GetAsync("/api/v1/flights/route-prices?from=GYD&to=IST,SAW");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<RouteStartingPriceDto>>>(JsonOptions);
            Assert.NotNull(result);
            Assert.True(result.Success);

            var ist = Assert.Single(result.Data!);
            Assert.Equal("GYD", ist.DepartureAirportIata);
            Assert.Equal("IST", ist.ArrivalAirportIata);
            Assert.Equal(_factory.TestFlight1Id, ist.FlightId);
            Assert.Equal(new DateOnly(2026, 11, 10), ist.DepartureDateLocal);
            // Departure within the 3-day last-minute window: 150 x 1.2
            Assert.Equal(180m, ist.StartingPrice);
            Assert.Equal(180, ist.DurationMinutes);
            Assert.Equal(0, ist.Stops);
        }
        finally
        {
            _factory.Clock.SetUtcNow(previousNow);
        }
    }

    [Fact]
    public async Task RoutePrices_InvalidAirportCode_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/v1/flights/route-prices?from=GYD&to=ISTANBUL");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Male", "Male")]
    [InlineData("Female", "Female")]
    [InlineData("Other", null)]
    [InlineData("", null)]
    public async Task SeatMap_OccupantType_ComesOnlyFromRealPassengerGender(string gender, string? expectedType)
    {
        int flight1Id = _factory.TestFlight1Id;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ticket = await context.Tickets.Include(t => t.Passenger).SingleAsync(t => t.FlightId == flight1Id);
            ticket.Passenger.Gender = gender;
            await context.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/flights/{flight1Id}/seatmap");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var seatMap = (await response.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions))!.Data!;
        var occupied = Assert.Single(seatMap.Rows.SelectMany(r => r.Seats), s => s.Status == SeatStatus.Occupied);
        Assert.Equal(expectedType, occupied.OccupantType);
    }
}
