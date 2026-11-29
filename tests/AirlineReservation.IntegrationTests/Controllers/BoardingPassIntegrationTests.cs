using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Identity;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Application.Features.Bookings.Commands.Checkout;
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

public class BoardingPassIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private int _testFlightId;
    private List<Seat> _testSeats = [];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public BoardingPassIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.EnsureDatabaseCreatedAsync();
        await _factory.ClearTestDataAsync();
        await _factory.SeedTestDataAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var airline = await context.Airlines.FirstAsync();
        var aircraft = await context.Aircrafts.FirstAsync(a => a.TailNumber == "TEST-B738-1");
        var dep = await context.Airports.FirstAsync(a => a.IataCode == "GYD");
        var arr = await context.Airports.FirstAsync(a => a.IataCode == "IST");

        var seats = new List<Seat>();
        foreach (var col in new[] { "A", "B" })
        {
            seats.Add(new Seat
            {
                AircraftId = aircraft.Id,
                SeatNumber = $"10{col}",
                RowNumber = 10,
                ColumnLetter = col,
                SeatClass = SeatClass.Economy,
                BasePriceMultiplier = 1.0m,
                IsWindow = col == "A",
                IsAisle = col == "B"
            });
        }
        context.Seats.AddRange(seats);
        await context.SaveChangesAsync();

        var departureTime = _factory.Clock.GetUtcNow().UtcDateTime.AddDays(3);
        var flight = new Flight
        {
            FlightNumber = $"BP-{Random.Shared.Next(1000, 9999)}",
            AirlineId = airline.Id,
            AircraftId = aircraft.Id,
            DepartureAirportId = dep.Id,
            ArrivalAirportId = arr.Id,
            DepartureTimeUtc = departureTime,
            ArrivalTimeUtc = departureTime.AddHours(3),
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

    private async Task<(AppUser User, string Token)> CreateUserAndTokenAsync(string email, string role = "Customer")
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
            LastName = "Passenger",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, "Password123!");
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to create test user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        var token = tokenService.GenerateToken(new TokenUserInfo(user.Id, user.Email!, user.FirstName, user.LastName, [role]));
        return (user, token.AccessToken);
    }

    private async Task<CheckoutResultDto> CreateBookingViaCheckoutAsync(HttpClient client, int flightId, int seatId)
    {
        var holdResp = await client.PostAsJsonAsync($"/api/v1/flights/{flightId}/holds", new SeatHoldRequestDto([seatId]));
        Assert.Equal(HttpStatusCode.OK, holdResp.StatusCode);

        var command = new CheckoutCommand
        {
            FlightId = flightId,
            Passengers =
            [
                new CheckoutPassengerDto
                {
                    FirstName = "Samir",
                    LastName = "Mammadov",
                    PassportNumber = "AZE12345678",
                    DateOfBirth = new DateTime(1992, 5, 14),
                    SeatId = seatId
                }
            ],
            Contact = new CheckoutContactDto
            {
                Email = "samir@example.com",
                PhoneNumber = "+994501234567"
            },
            Card = new CardPaymentDto
            {
                CardNumber = "4111111111111111",
                CardHolderName = "SAMIR MAMMADOV",
                ExpiryMonthYear = "12/28",
                Cvv = "123"
            }
        };

        var checkoutResp = await client.PostAsJsonAsync("/api/v1/bookings/checkout", command);
        Assert.Equal(HttpStatusCode.Created, checkoutResp.StatusCode);

        var checkoutResult = await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<CheckoutResultDto>>(JsonOptions);
        Assert.NotNull(checkoutResult);
        Assert.True(checkoutResult.Success);
        Assert.NotNull(checkoutResult.Data);

        return checkoutResult.Data;
    }

    [Fact]
    public async Task GetBoardingPass_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/v1/bookings/1/boarding-pass");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetBoardingPass_AuthenticatedOwner_ConfirmedBooking_ReturnsValidPdf()
    {
        var (_, token) = await CreateUserAndTokenAsync("owner_bp@airline.test");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var checkout = await CreateBookingViaCheckoutAsync(client, _testFlightId, _testSeats[0].Id);

        var response = await client.GetAsync($"/api/v1/bookings/{checkout.BookingId}/boarding-pass");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var fileBytes = await response.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(fileBytes);
        Assert.True(fileBytes.Length > 1000, "PDF file should be greater than 1KB");

        // Verify PDF Magic Bytes: %PDF
        Assert.Equal(0x25, fileBytes[0]); // %
        Assert.Equal(0x50, fileBytes[1]); // P
        Assert.Equal(0x44, fileBytes[2]); // D
        Assert.Equal(0x46, fileBytes[3]); // F
    }

    [Fact]
    public async Task GetBoardingPass_OtherUser_ReturnsForbidden()
    {
        var (_, tokenA) = await CreateUserAndTokenAsync("user_a_bp@airline.test");
        var (_, tokenB) = await CreateUserAndTokenAsync("user_b_bp@airline.test");

        var clientA = _factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        var checkout = await CreateBookingViaCheckoutAsync(clientA, _testFlightId, _testSeats[0].Id);

        var clientB = _factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var response = await clientB.GetAsync($"/api/v1/bookings/{checkout.BookingId}/boarding-pass");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetBoardingPass_Admin_CanDownloadCustomerBoardingPass()
    {
        var (_, customerToken) = await CreateUserAndTokenAsync("cust_for_admin_bp@airline.test");
        var (_, adminToken) = await CreateUserAndTokenAsync("admin_bp@airline.test", role: "Admin");

        var customerClient = _factory.CreateClient();
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var checkout = await CreateBookingViaCheckoutAsync(customerClient, _testFlightId, _testSeats[0].Id);

        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var response = await adminClient.GetAsync($"/api/v1/bookings/{checkout.BookingId}/boarding-pass");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var fileBytes = await response.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(fileBytes);
        Assert.Equal(0x25, fileBytes[0]); // %
        Assert.Equal(0x50, fileBytes[1]); // P
        Assert.Equal(0x44, fileBytes[2]); // D
        Assert.Equal(0x46, fileBytes[3]); // F
    }
}
