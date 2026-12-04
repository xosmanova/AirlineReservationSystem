using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

/// <summary>
/// B-31: the public review limit is clamped; moderation and flight status input is validated
/// (400 instead of 500 or a bogus value in the database); enums are accepted only by name.
/// </summary>
public class InputValidationIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public InputValidationIntegrationTests(CustomWebApplicationFactory factory)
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

    private static StringContent Json(string raw) => new(raw, Encoding.UTF8, "application/json");

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = CustomWebApplicationFactory.TestAdminEmail, password = _factory.TestAdminCredential });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<JsonElement>>(JsonOptions);
        var token = loginPayload!.Data.GetProperty("accessToken").GetString();

        var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return adminClient;
    }

    private async Task<int> SeedReviewsAsync(int count, ReviewStatus status)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reviews = Enumerable.Range(1, count)
            .Select(i => new Review { PassengerName = $"Passenger {i}", Rating = 5, Comment = $"Comment {i}", Status = status })
            .ToList();
        db.Reviews.AddRange(reviews);
        await db.SaveChangesAsync();
        return reviews[0].Id;
    }

    private async Task<Review> GetReviewAsync(int id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Reviews.AsNoTracking().SingleAsync(r => r.Id == id);
    }

    [Theory]
    [InlineData("?limit=100000", 50)]
    [InlineData("?limit=-5", 1)]
    [InlineData("?limit=0", 1)]
    [InlineData("", 6)]
    public async Task ApprovedReviews_LimitIsClampedTo1Through50(string query, int expectedCount)
    {
        await SeedReviewsAsync(60, ReviewStatus.Approved);

        var response = await _client.GetAsync($"/api/v1/reviews/approved{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ReviewDto>>>(JsonOptions);
        Assert.Equal(expectedCount, result!.Data!.Count);
    }

    [Theory]
    [InlineData("""{"status":99}""")]
    [InlineData("""{"status":1}""")]
    [InlineData("""{"status":"99"}""")]
    [InlineData("""{"status":"Pending"}""")]
    [InlineData("""{"status":"Unknown"}""")]
    public async Task Moderate_InvalidStatus_Returns400_AndLeavesTheReviewUnchanged(string body)
    {
        var reviewId = await SeedReviewsAsync(1, ReviewStatus.Pending);
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PutAsync($"/api/v1/reviews/{reviewId}/moderate", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var review = await GetReviewAsync(reviewId);
        Assert.Equal(ReviewStatus.Pending, review.Status);
        Assert.Null(review.ModeratedAtUtc);
    }

    [Fact]
    public async Task Moderate_NotesOver500Characters_Returns400_Not500()
    {
        var reviewId = await SeedReviewsAsync(1, ReviewStatus.Pending);
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PutAsJsonAsync(
            $"/api/v1/reviews/{reviewId}/moderate",
            new { status = "Rejected", moderatorNotes = new string('x', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ReviewStatus.Pending, (await GetReviewAsync(reviewId)).Status);
    }

    [Fact]
    public async Task Moderate_ByName_WithNotesAtTheLimit_Succeeds()
    {
        var reviewId = await SeedReviewsAsync(1, ReviewStatus.Pending);
        using var admin = await CreateAdminClientAsync();

        // The admin panel sends the status by name
        var response = await admin.PutAsJsonAsync(
            $"/api/v1/reviews/{reviewId}/moderate",
            new { status = "Approved", moderatorNotes = new string('x', 500) });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var review = await GetReviewAsync(reviewId);
        Assert.Equal(ReviewStatus.Approved, review.Status);
        Assert.Equal(500, review.ModeratorNotes!.Length);
    }

    [Theory]
    [InlineData("""{"status":99}""")]
    [InlineData("""{"status":2}""")]
    [InlineData("""{"status":"99"}""")]
    [InlineData("""{}""")]
    public async Task UpdateFlightStatus_InvalidStatus_Returns400_AndLeavesTheFlightUnchanged(string body)
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsync($"/api/v1/flights/{_factory.TestFlight1Id}/status", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var flight = await db.Flights.AsNoTracking().SingleAsync(f => f.Id == _factory.TestFlight1Id);
        Assert.Equal(FlightStatus.Scheduled, flight.Status);
    }

    [Fact]
    public async Task UpdateFlightStatus_ByName_StillWorks()
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.PostAsync($"/api/v1/flights/{_factory.TestFlight1Id}/status", Json("""{"status":"Delayed"}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
