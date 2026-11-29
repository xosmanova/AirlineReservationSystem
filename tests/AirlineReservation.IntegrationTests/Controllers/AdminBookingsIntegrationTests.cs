using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class AdminBookingsIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public AdminBookingsIntegrationTests(CustomWebApplicationFactory factory)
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

    private async Task SeedBookingsAsync(AppDbContext context)
    {
        var user = await context.Users.FirstAsync();
        var flight = await context.Flights
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.Airline)
            .FirstAsync();

        var aircraft = await context.Aircrafts.FirstAsync(a => a.Id == flight.AircraftId);
        var seat1 = new Seat { AircraftId = aircraft.Id, SeatNumber = "98A", RowNumber = 98, ColumnLetter = "A", SeatClass = SeatClass.Economy };
        var seat2 = new Seat { AircraftId = aircraft.Id, SeatNumber = "98B", RowNumber = 98, ColumnLetter = "B", SeatClass = SeatClass.Economy };
        context.Seats.AddRange(seat1, seat2);
        await context.SaveChangesAsync();

        var passenger1 = new Passenger
        {
            FirstName = "Kamran",
            LastName = "Rustamli",
            PassportNumber = "AZE12345678",
            DateOfBirth = new DateTime(1990, 1, 1),
            Gender = "Male"
        };
        var passenger2 = new Passenger
        {
            FirstName = "Leyla",
            LastName = "Mammadova",
            PassportNumber = "AZE87654321",
            DateOfBirth = new DateTime(1995, 5, 5),
            Gender = "Female"
        };
        context.Passengers.AddRange(passenger1, passenger2);
        await context.SaveChangesAsync();

        var booking1 = new Booking
        {
            PnrCode = "ADM001",
            UserId = user.Id,
            ContactEmail = "kamran.rustamli@admin-test.com",
            ContactPhone = "+994501112233",
            TotalAmount = 200m,
            Status = BookingStatus.Confirmed,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            Payment = new Payment
            {
                Amount = 200m,
                PaymentDate = DateTime.UtcNow.AddDays(-2),
                PaymentMethod = "CreditCard",
                TransactionReference = "TXN-ADM-001",
                Status = PaymentStatus.Success
            }
        };

        var ticket1 = new Ticket
        {
            Booking = booking1,
            FlightId = flight.Id,
            PassengerId = passenger1.Id,
            SeatId = seat1.Id,
            TicketNumber = "ET-ADM001-1",
            Price = 200m
        };
        booking1.Tickets.Add(ticket1);

        var booking2 = new Booking
        {
            PnrCode = "ADM002",
            UserId = user.Id,
            ContactEmail = "leyla.mammadova@admin-test.com",
            ContactPhone = "+994504445566",
            TotalAmount = 350m,
            Status = BookingStatus.Cancelled,
            RefundAmount = 280m,
            CancelledAtUtc = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            Payment = new Payment
            {
                Amount = 350m,
                PaymentDate = DateTime.UtcNow.AddDays(-5),
                PaymentMethod = "CreditCard",
                TransactionReference = "TXN-ADM-002",
                Status = PaymentStatus.Refunded
            }
        };

        var ticket2 = new Ticket
        {
            Booking = booking2,
            FlightId = flight.Id,
            PassengerId = passenger2.Id,
            SeatId = seat2.Id,
            TicketNumber = "ET-ADM002-1",
            Price = 350m,
            IsCancelled = true,
            CancelledAtUtc = DateTime.UtcNow.AddHours(-1)
        };
        booking2.Tickets.Add(ticket2);

        context.Bookings.AddRange(booking1, booking2);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task Admin_Can_Get_All_Bookings_Paginated()
    {
        // Arrange
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SeedBookingsAsync(context);
        }

        using var adminClient = await CreateAdminClientAsync();

        // Act
        var response = await adminClient.GetAsync("/api/v1/bookings?pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<AdminBookingDto>>>(JsonOptions);
        Assert.NotNull(envelope);
        Assert.True(envelope.Success);
        Assert.NotNull(envelope.Data);
        Assert.True(envelope.Data.TotalCount >= 2);
        Assert.Contains(envelope.Data.Items, b => b.PnrCode == "ADM001");
        Assert.Contains(envelope.Data.Items, b => b.PnrCode == "ADM002");
    }

    [Fact]
    public async Task Admin_Can_Search_Bookings_By_Pnr_Email_And_LastName()
    {
        // Arrange
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SeedBookingsAsync(context);
        }

        using var adminClient = await CreateAdminClientAsync();

        // 1. Search by PNR
        var pnrResp = await adminClient.GetAsync("/api/v1/bookings?search=ADM001");
        Assert.Equal(HttpStatusCode.OK, pnrResp.StatusCode);
        var pnrEnvelope = await pnrResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<AdminBookingDto>>>(JsonOptions);
        Assert.Single(pnrEnvelope!.Data!.Items);
        Assert.Equal("ADM001", pnrEnvelope.Data.Items[0].PnrCode);

        // 2. Search by Email
        var emailResp = await adminClient.GetAsync("/api/v1/bookings?search=leyla.mammadova");
        Assert.Equal(HttpStatusCode.OK, emailResp.StatusCode);
        var emailEnvelope = await emailResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<AdminBookingDto>>>(JsonOptions);
        Assert.Single(emailEnvelope!.Data!.Items);
        Assert.Equal("ADM002", emailEnvelope.Data.Items[0].PnrCode);

        // 3. Search by Passenger Last Name
        var nameResp = await adminClient.GetAsync("/api/v1/bookings?search=Rustamli");
        Assert.Equal(HttpStatusCode.OK, nameResp.StatusCode);
        var nameEnvelope = await nameResp.Content.ReadFromJsonAsync<ApiResponse<PagedResult<AdminBookingDto>>>(JsonOptions);
        Assert.Single(nameEnvelope!.Data!.Items);
        Assert.Equal("ADM001", nameEnvelope.Data.Items[0].PnrCode);
    }

    [Fact]
    public async Task Admin_Can_Filter_Bookings_By_Status()
    {
        // Arrange
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SeedBookingsAsync(context);
        }

        using var adminClient = await CreateAdminClientAsync();

        // Filter Cancelled
        var response = await adminClient.GetAsync("/api/v1/bookings?status=Cancelled");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<AdminBookingDto>>>(JsonOptions);
        Assert.NotNull(envelope?.Data);
        Assert.All(envelope.Data.Items, b => Assert.Equal("Cancelled", b.Status));
        Assert.Contains(envelope.Data.Items, b => b.PnrCode == "ADM002");
    }

    [Fact]
    public async Task Anonymous_Or_NonAdmin_User_Cannot_Access_Admin_Bookings_Endpoint()
    {
        // Anonymous request
        var anonResp = await _client.GetAsync("/api/v1/bookings");
        Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);
    }

    [Fact]
    public async Task Admin_Can_Get_Booking_Details_By_Id()
    {
        // Arrange
        int bookingId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SeedBookingsAsync(context);
            var booking = await context.Bookings.FirstAsync(b => b.PnrCode == "ADM001");
            bookingId = booking.Id;
        }

        using var adminClient = await CreateAdminClientAsync();

        // Act
        var response = await adminClient.GetAsync($"/api/v1/bookings/{bookingId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<BookingDetailsDto>>(JsonOptions);
        Assert.NotNull(envelope?.Data);
        Assert.Equal("ADM001", envelope.Data.PnrCode);
        Assert.Equal("Confirmed", envelope.Data.Status);
        Assert.Single(envelope.Data.Tickets);
        Assert.Equal("Kamran", envelope.Data.Tickets[0].PassengerFirstName);
        Assert.Equal("Rustamli", envelope.Data.Tickets[0].PassengerLastName);
        Assert.NotNull(envelope.Data.Payment);
        Assert.Equal("Success", envelope.Data.Payment.Status);
    }

    [Fact]
    public async Task Admin_Can_Cancel_Booking_And_Seats_Are_Liberated_And_Refund_Is_Recorded()
    {
        // Arrange
        int bookingId;
        int flightId;
        int seatId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SeedBookingsAsync(context);
            var booking = await context.Bookings
                .Include(b => b.Tickets)
                .FirstAsync(b => b.PnrCode == "ADM001");
            bookingId = booking.Id;
            flightId = booking.Tickets.First().FlightId;
            seatId = booking.Tickets.First().SeatId;
        }

        using var adminClient = await CreateAdminClientAsync();

        // Act: Admin cancels the booking
        var cancelResponse = await adminClient.PostAsync($"/api/v1/bookings/{bookingId}/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        var envelope = await cancelResponse.Content.ReadFromJsonAsync<ApiResponse<BookingDetailsDto>>(JsonOptions);
        Assert.NotNull(envelope?.Data);
        Assert.Equal("Cancelled", envelope.Data.Status);
        Assert.NotNull(envelope.Data.RefundAmount);
        Assert.True(envelope.Data.RefundAmount.Value > 0);

        // Verify database state: Booking is Cancelled, Ticket is Cancelled, Payment is Refunded
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var dbBooking = await context.Bookings
                .Include(b => b.Tickets)
                .Include(b => b.Payment)
                .FirstAsync(b => b.Id == bookingId);

            Assert.Equal(BookingStatus.Cancelled, dbBooking.Status);
            Assert.True(dbBooking.Tickets.First().IsCancelled);
            Assert.Equal(PaymentStatus.Refunded, dbBooking.Payment?.Status);
        }

        // Verify seat map: the seat is now Available again
        var seatMapResp = await _client.GetAsync($"/api/v1/flights/{flightId}/seats");
        Assert.Equal(HttpStatusCode.OK, seatMapResp.StatusCode);
        var seatMapEnvelope = await seatMapResp.Content.ReadFromJsonAsync<ApiResponse<SeatMapDto>>(JsonOptions);
        var seatMapItem = seatMapEnvelope?.Data?.Rows.SelectMany(r => r.Seats).FirstOrDefault(s => s.Id == seatId);
        Assert.NotNull(seatMapItem);
        Assert.Equal(SeatStatus.Available, seatMapItem.Status);
    }
}
