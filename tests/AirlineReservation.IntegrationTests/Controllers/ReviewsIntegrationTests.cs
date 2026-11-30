using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Domain.Enums;
using AirlineReservation.IntegrationTests.Fixtures;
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

    [Fact]
    public async Task CreateReview_AnonymousUser_SubmitsSuccessfullyWithPendingStatus()
    {
        var payload = new CreateReviewDto
        {
            PassengerName = "Murad Ismayilov",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Uçuş və xidmət həqiqətən əla idi, çox razı qaldım!"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/reviews", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<ReviewDto>>(JsonOptions);
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Pending", result.Data.Status);
        Assert.Equal("Murad Ismayilov", result.Data.PassengerName);
    }

    [Fact]
    public async Task ReviewModerationFlow_AdminCanApprovePendingReview_AndItAppearsInApprovedList()
    {
        // 1. Submit review
        var createPayload = new CreateReviewDto
        {
            PassengerName = "Samir Həsənov",
            FlightNumber = "J2-102",
            Rating = 5,
            Comment = "Vaxtında çatdıq, hər şey yüksək səviyyədə təşkil olunmuşdu."
        };
        var createRes = await _client.PostAsJsonAsync("/api/v1/reviews", createPayload);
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
        var modRes = await adminClient.PutAsJsonAsync($"/api/v1/reviews/{reviewId}/moderate", moderatePayload);
        Assert.Equal(HttpStatusCode.OK, modRes.StatusCode);

        // 4. After approval: MUST be in approved list
        var approvedAfter = await _client.GetFromJsonAsync<ApiResponse<List<ReviewDto>>>("/api/v1/reviews/approved", JsonOptions);
        Assert.Contains(approvedAfter!.Data!, r => r.Id == reviewId);
    }
}
