using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Auth;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class ReviewsIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ReviewsIntegrationTests(CustomWebApplicationFactory factory)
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
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return adminClient;
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateCustomerClientAsync(BookingStatus? bookingStatus = null)
    {
        var email = $"reviewer-{Guid.NewGuid():N}@airline.test";
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequestDto(email, $"TestAuth!{Guid.NewGuid():N}aA1", "Murad", "Ismayilov"));

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var payload = await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        var userId = payload!.Data!.User.Id;

        if (bookingStatus.HasValue)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Bookings.Add(new Booking
            {
                PnrCode = $"RV{Guid.NewGuid():N}"[..6].ToUpperInvariant(),
                UserId = userId,
                TotalAmount = 220m,
                Status = bookingStatus.Value,
                ContactEmail = email,
                ContactPhone = "+994501112233"
            });
            await db.SaveChangesAsync();
        }

        var customerClient = _factory.CreateClient();
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload.Data.AccessToken);
        return (customerClient, userId);
    }

    [Fact]
    public async Task CreateReview_AnonymousUser_ReturnsUnauthorized()
    {
        var payload = new CreateReviewDto
        {
            PassengerName = "Anonim User",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Qeydiyyatsız rəy göndərmək mümkün olmamalıdır."
        };

        var response = await _client.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateReview_AuthenticatedUserWithoutBooking_ReturnsForbidden()
    {
        var (customerClient, _) = await CreateCustomerClientAsync();
        var payload = new CreateReviewDto
        {
            PassengerName = "Murad Ismayilov",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Sifarişi olmayan istifadəçi rəy yaza bilməməlidir."
        };

        var response = await customerClient.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateReview_AuthenticatedUserWithOnlyCancelledBooking_ReturnsForbidden()
    {
        var (customerClient, _) = await CreateCustomerClientAsync(BookingStatus.Cancelled);
        var payload = new CreateReviewDto
        {
            PassengerName = "Murad Ismayilov",
            FlightNumber = "J2-101",
            Rating = 4,
            Comment = "Yalnız ləğv edilmiş rezervasiya ilə rəy yazmaq olmaz."
        };

        var response = await customerClient.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateReview_AuthenticatedUserWithConfirmedBooking_SubmitsSuccessfullyWithPendingStatus()
    {
        var (customerClient, _) = await CreateCustomerClientAsync(BookingStatus.Confirmed);
        var payload = new CreateReviewDto
        {
            PassengerName = "Murad Ismayilov",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Uçuş və xidmət həqiqətən əla idi, çox razı qaldım!"
        };

        var response = await customerClient.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ReviewDto>>(JsonOptions);
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Pending", result.Data.Status);
        Assert.Equal(ApiCodes.ReviewSubmitted, result.Code);
        Assert.Equal("Murad Ismayilov", result.Data.PassengerName);
    }

    [Fact]
    public async Task CreateReview_AuthenticatedUserWithCompletedBooking_SubmitsSuccessfullyWithPendingStatus()
    {
        var (customerClient, _) = await CreateCustomerClientAsync(BookingStatus.Completed);
        var payload = new CreateReviewDto
        {
            PassengerName = "Leyla Məmmədova",
            FlightNumber = "J2-204",
            Rating = 5,
            Comment = "Tamamlanmış uçuşdan sonra rəyim: xidmət əla idi!"
        };

        var response = await customerClient.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ReviewDto>>(JsonOptions);
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Pending", result.Data.Status);
        Assert.Equal("Leyla Məmmədova", result.Data.PassengerName);
    }

    [Fact]
    public async Task ReviewModerationFlow_AdminCanApprovePendingReview_AndItAppearsInApprovedList()
    {
        // 1. Authenticated customer with confirmed booking submits review
        var (customerClient, _) = await CreateCustomerClientAsync(BookingStatus.Confirmed);
        var createPayload = new CreateReviewDto
        {
            PassengerName = "Samir Həsənov",
            FlightNumber = "J2-102",
            Rating = 5,
            Comment = "Vaxtında çatdıq, hər şey yüksək səviyyədə təşkil olunmuşdu."
        };
        var createRes = await customerClient.PostAsJsonAsync("/api/v1/reviews", createPayload);
        Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<ApiResponse<ReviewDto>>(JsonOptions);
        int reviewId = created!.Data!.Id;

        // 2. Before approval: should NOT be in approved list
        var approvedBefore = await _client.GetFromJsonAsync<ApiResponse<List<ReviewDto>>>("/api/v1/reviews/approved", JsonOptions);
        Assert.DoesNotContain(approvedBefore!.Data!, r => r.Id == reviewId);

        // 3. Admin approves review
        var adminClient = await CreateAdminClientAsync();
        var moderatePayload = new ModerateReviewDto
        {
            Status = ReviewStatus.Approved,
            ModeratorNotes = "Uyğundur."
        };
        var modRes = await adminClient.PutAsJsonAsync($"/api/v1/reviews/{reviewId}/moderate", moderatePayload, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, modRes.StatusCode);

        // 4. After approval: MUST be in approved list
        var approvedAfter = await _client.GetFromJsonAsync<ApiResponse<List<ReviewDto>>>("/api/v1/reviews/approved", JsonOptions);
        Assert.Contains(approvedAfter!.Data!, r => r.Id == reviewId);
    }

    [Fact]
    public async Task CreateReview_WithAdminRole_ReturnsForbidden()
    {
        var adminClient = await CreateAdminClientAsync();
        var payload = new CreateReviewDto
        {
            PassengerName = "System Administrator",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Admin hesabı ilə rəy göndərmək mümkün olmamalıdır."
        };

        var response = await adminClient.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
