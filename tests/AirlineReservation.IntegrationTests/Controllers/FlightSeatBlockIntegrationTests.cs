using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Identity;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Identity.Entities;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class FlightSeatBlockIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private int _testFlightId;
    private int _departureAirportId;
    private int _arrivalAirportId;
    private DateTime _departureDate;
    private List<Seat> _testSeats = [];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public FlightSeatBlockIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.ClearTestDataAsync();
        await _factory.SeedTestDataAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var airline = await context.Airlines.FirstAsync();
        var dep = await context.Airports.FirstAsync(a => a.IataCode == "GYD");
        var arr = await context.Airports.FirstAsync(a => a.IataCode == "IST");
        _departureAirportId = dep.Id;
        _arrivalAirportId = arr.Id;

        var aircraft = new Aircraft
        {
            Model = "Airbus A320-BlockTest",
            TailNumber = $"TB-{Guid.NewGuid():N}"[..10].ToUpperInvariant(),
            TotalSeats = 6,
            AirlineId = airline.Id
        };
        context.Aircrafts.Add(aircraft);
        await context.SaveChangesAsync();

        var seats = new List<Seat>();
        for (int row = 1; row <= 2; row++)
        {
            foreach (var col in new[] { "A", "B", "C" })
            {
                seats.Add(new Seat
                {
                    AircraftId = aircraft.Id,
                    SeatNumber = $"{row}{col}",
                    RowNumber = row,
                    ColumnLetter = col,
                    SeatClass = row == 1 ? SeatClass.Business : SeatClass.Economy,
                    BasePriceMultiplier = row == 1 ? 2.0m : 1.0m,
                    IsWindow = col is "A" or "C",
                    IsAisle = col == "B"
                });
            }
        }
        context.Seats.AddRange(seats);
        await context.SaveChangesAsync();

        _departureDate = _factory.Clock.GetUtcNow().UtcDateTime.Date.AddDays(5);
        var depTime = _departureDate.AddHours(14);
        var arrTime = depTime.AddHours(3);

        var flight = new Flight
        {
            FlightNumber = $"J2-{Random.Shared.Next(1000, 9999)}",
            AirlineId = airline.Id,
            AircraftId = aircraft.Id,
            DepartureAirportId = dep.Id,
            ArrivalAirportId = arr.Id,
            DepartureTimeUtc = depTime,
            ArrivalTimeUtc = arrTime,
            BasePrice = 150m,
            Stops = 0,
            Status = FlightStatus.Scheduled
        };
        context.Flights.Add(flight);
        await context.SaveChangesAsync();

        _testFlightId = flight.Id;
        _testSeats = seats;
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

    private async Task<HttpClient> CreateUserClientAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "Customer",
            EmailConfirmed = true
        };
        await userManager.CreateAsync(user, "Password123!");
        await userManager.AddToRoleAsync(user, "Customer");

        var tokenInfo = new TokenUserInfo(user.Id, user.Email!, user.FirstName, user.LastName, ["Customer"]);
        var tokenResult = tokenService.GenerateToken(tokenInfo);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenResult.AccessToken);
        return client;
    }

    [Fact]
    public async Task Admin_Can_Block_Seat_And_Client_SeatMap_Shows_Blocked()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seatToBlock = _testSeats.First(s => s.SeatNumber == "1A");

        // Act: Admin blocks 1A
        var blockResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seatToBlock.Id}/block",
            new BlockSeatRequestDto { Reason = "Crew Rest" });

        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);

        // Assert: Client calls seat map, 1A has status Blocked
        var mapResp = await _client.GetAsync($"/api/v1/flights/{_testFlightId}/seatmap");
        Assert.Equal(HttpStatusCode.OK, mapResp.StatusCode);

        var map = await mapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions);
        Assert.NotNull(map?.Data);

        var seat1A = map.Data.Rows.SelectMany(r => r.Seats).First(s => s.Id == seatToBlock.Id);
        Assert.Equal(SeatStatus.Blocked, seat1A.Status);
    }

    [Fact]
    public async Task Client_Cannot_Hold_Or_Book_Blocked_Seat_Returns_Conflict()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        using var userClient = await CreateUserClientAsync("block_client@test.com");
        var seatToBlock = _testSeats.First(s => s.SeatNumber == "2A");

        // Admin blocks 2A
        var blockResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seatToBlock.Id}/block",
            new BlockSeatRequestDto { Reason = "Maintenance" });
        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);

        // Act: Client attempts to hold 2A
        var holdResp = await userClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/holds",
            new SeatHoldRequestDto([seatToBlock.Id]));

        // Assert: 409 Conflict
        Assert.Equal(HttpStatusCode.Conflict, holdResp.StatusCode);
        var err = await holdResp.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.NotNull(err);
        Assert.Contains("blocked", err.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Search_Available_Seats_Decreases_When_Seat_Is_Blocked_And_Preserves_Parity()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        string dateStr = _departureDate.ToString("yyyy-MM-dd");

        // 1. Initial Search: All 6 seats available
        var initialSearchResp = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={_departureAirportId}&arrivalAirportId={_arrivalAirportId}&departureDate={dateStr}");
        var initialSearch = await initialSearchResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        var flightBefore = initialSearch!.Data!.Items.First(f => f.Id == _testFlightId);
        Assert.Equal(6, flightBefore.AvailableSeatsCount);

        // 2. Admin blocks 2 seats
        var seat1 = _testSeats[0];
        var seat2 = _testSeats[1];
        await adminClient.PostAsJsonAsync($"/api/v1/flights/{_testFlightId}/seats/{seat1.Id}/block", new BlockSeatRequestDto { Reason = "Blocked 1" });
        await adminClient.PostAsJsonAsync($"/api/v1/flights/{_testFlightId}/seats/{seat2.Id}/block", new BlockSeatRequestDto { Reason = "Blocked 2" });

        // 3. Search after block: Available seats must decrease to 4
        var searchRespAfter = await _client.GetAsync(
            $"/api/v1/flights/search?departureAirportId={_departureAirportId}&arrivalAirportId={_arrivalAirportId}&departureDate={dateStr}");
        var searchAfter = await searchRespAfter.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        var flightAfter = searchAfter!.Data!.Items.First(f => f.Id == _testFlightId);
        Assert.Equal(4, flightAfter.AvailableSeatsCount);

        // 4. SeatMap available seats must also be 4
        var mapResp = await _client.GetAsync($"/api/v1/flights/{_testFlightId}/seatmap");
        var map = await mapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions);
        Assert.Equal(4, map!.Data!.AvailableSeatsCount);

        // 5. Parity rule maintained: Search.Available == SeatMap(Available + Held)
        Assert.Equal(flightAfter.AvailableSeatsCount, map.Data.AvailableSeatsCount + map.Data.HeldSeatsCount);
    }

    [Fact]
    public async Task Admin_Cannot_Block_Already_Booked_Seat_Returns_Conflict()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seatToBook = _testSeats.First(s => s.SeatNumber == "1C");

        // Create an active confirmed ticket on this seat
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await context.Users.FirstAsync();

            var passenger = new Passenger
            {
                FirstName = "Kamran",
                LastName = "Əliyev",
                PassportNumber = "AZE991122",
                DateOfBirth = new DateTime(1990, 1, 1),
                Gender = "Male"
            };
            context.Passengers.Add(passenger);

            var booking = new Booking
            {
                PnrCode = "BK1234",
                Status = BookingStatus.Confirmed,
                TotalAmount = 300m,
                ContactEmail = "test@test.com",
                ContactPhone = "+994501234567",
                UserId = user.Id
            };
            context.Bookings.Add(booking);

            var ticket = new Ticket
            {
                TicketNumber = "TK-9988",
                FlightId = _testFlightId,
                SeatId = seatToBook.Id,
                Passenger = passenger,
                Booking = booking,
                Price = 300m,
                IsCancelled = false,
                IsDeleted = false
            };
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();
        }

        // Act: Admin attempts to block the booked seat
        var blockResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seatToBook.Id}/block",
            new BlockSeatRequestDto { Reason = "Trying to block booked seat" });

        // Assert: 409 Conflict
        Assert.Equal(HttpStatusCode.Conflict, blockResp.StatusCode);
        var err = await blockResp.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.NotNull(err);
        Assert.Contains("Rezerv edilmiş (dolu) oturacağı bloklamaq olmaz", err.Message);
    }

    [Fact]
    public async Task Admin_Can_Unblock_Seat_And_Availability_Is_Restored()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seat = _testSeats.First(s => s.SeatNumber == "2B");

        // 1. Block the seat
        var blockResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seat.Id}/block",
            new BlockSeatRequestDto { Reason = "Temporary Block" });
        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);

        // 2. Unblock the seat
        var unblockResp = await adminClient.DeleteAsync($"/api/v1/flights/{_testFlightId}/seats/{seat.Id}/block");
        Assert.Equal(HttpStatusCode.OK, unblockResp.StatusCode);

        // 3. Verify seat map shows Available
        var mapResp = await _client.GetAsync($"/api/v1/flights/{_testFlightId}/seatmap");
        var map = await mapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions);
        var seatItem = map!.Data!.Rows.SelectMany(r => r.Seats).First(s => s.Id == seat.Id);
        Assert.Equal(SeatStatus.Available, seatItem.Status);
    }

    [Fact]
    public async Task GetFlightSeatBlocks_Returns_Active_Blocks()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seat = _testSeats.First(s => s.SeatNumber == "2C");

        await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seat.Id}/block",
            new BlockSeatRequestDto { Reason = "Security Hold" });

        // Act
        var blocksResp = await adminClient.GetAsync($"/api/v1/flights/{_testFlightId}/seats/blocks");

        // Assert
        Assert.Equal(HttpStatusCode.OK, blocksResp.StatusCode);
        var blocks = await blocksResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<FlightSeatBlockDto>>>(JsonOptions);
        Assert.NotNull(blocks?.Data);
        Assert.Contains(blocks.Data, b => b.SeatId == seat.Id && b.Reason == "Security Hold");
    }

    [Fact]
    public async Task GetFlightSeatInventory_Returns_Occupied_Passenger_Name_And_Blocked_Reason()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seatToBlock = _testSeats.First(s => s.SeatNumber == "1A");

        await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seatToBlock.Id}/block",
            new BlockSeatRequestDto { Reason = "VIP Protocol" });

        // Act
        var inventoryResp = await adminClient.GetAsync($"/api/v1/flights/{_testFlightId}/inventory");

        // Assert
        Assert.Equal(HttpStatusCode.OK, inventoryResp.StatusCode);
        var inventory = await inventoryResp.Content.ReadFromJsonAsync<ApiResponse<FlightSeatInventoryDto>>(JsonOptions);
        Assert.NotNull(inventory?.Data);
        Assert.Equal(_testFlightId, inventory.Data.FlightId);
        Assert.Equal(1, inventory.Data.BlockedSeatsCount);

        var seat1A = inventory.Data.Rows.SelectMany(r => r.Seats).First(s => s.Id == seatToBlock.Id);
        Assert.Equal(SeatStatus.Blocked, seat1A.Status);
        Assert.Equal("VIP Protocol", seat1A.BlockReason);
        Assert.Equal(CustomWebApplicationFactory.TestAdminEmail, seat1A.BlockedBy);
    }

    [Fact]
    public async Task BlockFlightSeat_Records_Admin_Jwt_Email_Claim_As_BlockedBy()
    {
        // Arrange
        using var adminClient = await CreateAdminClientAsync();
        var seat = _testSeats.First(s => s.SeatNumber == "1B");

        // Act
        var blockResp = await adminClient.PostAsJsonAsync(
            $"/api/v1/flights/{_testFlightId}/seats/{seat.Id}/block",
            new BlockSeatRequestDto { Reason = "Crew Reserve" });
        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);

        var blocksResp = await adminClient.GetAsync($"/api/v1/flights/{_testFlightId}/seats/blocks");
        Assert.Equal(HttpStatusCode.OK, blocksResp.StatusCode);
        var blocks = await blocksResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<FlightSeatBlockDto>>>(JsonOptions);

        // Assert
        Assert.NotNull(blocks?.Data);
        var createdBlock = Assert.Single(blocks.Data, b => b.SeatId == seat.Id);
        Assert.Equal(CustomWebApplicationFactory.TestAdminEmail, createdBlock.BlockedBy);
        Assert.Equal("Crew Reserve", createdBlock.Reason);
    }
}
