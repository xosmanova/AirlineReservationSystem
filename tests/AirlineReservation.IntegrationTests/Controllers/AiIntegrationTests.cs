using System.Net;
using System.Net.Http.Json;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Ai;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class AiIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AiIntegrationTests(CustomWebApplicationFactory factory)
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
    public async Task Chat_BaggageQuestion_Returns200WithSuggestions()
    {
        var request = new AiChatRequestDto
        {
            Message = "Baqaj qaydaları necədir və neçə kq apara bilərəm?",
            Language = "az"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Baggage", result.Data.Category);
        Assert.NotEmpty(result.Data.Answer);
        Assert.NotEmpty(result.Data.SuggestedQuestions);
    }

    [Fact]
    public async Task Chat_EnglishRefundQuestion_Returns200WithRefundDetails()
    {
        var request = new AiChatRequestDto
        {
            Message = "Can I get a refund if I cancel my flight?",
            Language = "en"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Refund", result.Data.Category);
        Assert.Equal("my-trips.html", result.Data.ActionUrl);
    }

    [Fact]
    public async Task Chat_CheapestFlightQuery_QueriesSqlDatabaseCorrectly()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var gyd = context.Airports.First(a => a.IataCode == "GYD");
            var saw = context.Airports.First(a => a.IataCode == "SAW");
            var azal = context.Airlines.First(a => a.Code == "J2");
            var aircraft = context.Aircrafts.First(a => a.TotalSeats == 180);

            var nowUtc = _factory.Clock.GetUtcNow().UtcDateTime;

            // Add a cheaper scheduled flight to SAW (Istanbul)
            context.Flights.Add(new Flight
            {
                FlightNumber = "J2-777",
                AirlineId = azal.Id,
                AircraftId = aircraft.Id,
                DepartureAirportId = gyd.Id,
                ArrivalAirportId = saw.Id,
                DepartureTimeUtc = nowUtc.AddDays(5).AddHours(6),
                ArrivalTimeUtc = nowUtc.AddDays(5).AddHours(9),
                BasePrice = 89m,
                Status = FlightStatus.Scheduled
            });

            await context.SaveChangesAsync();
        }

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", new AiChatRequestDto
        {
            Message = "Bakıdan İstanbula ən ucuz uçuş neçəyədir?",
            Language = "az"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal("CheapestFlight", result.Data.Category);
        Assert.Contains("J2-777", result.Data.Answer);
        Assert.Contains("89.00 ₼", result.Data.Answer);
        Assert.Contains("15.11.2026 10:00", result.Data.Answer);
    }

    [Fact]
    public async Task Chat_CheapestFlightQuery_WhenNoUpcomingFlights_ReturnsNotFound()
    {
        await _factory.ClearTestDataAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", new AiChatRequestDto
        {
            Message = "ən ucuz uçuşun qiyməti nə qədərdi",
            Language = "az"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result?.Data);
        Assert.Equal("CheapestFlight", result.Data.Category);
        Assert.Equal("Yaxın 30 gündə boş yeri olan reys tapılmadı.", result.Data.Answer);
    }
}
