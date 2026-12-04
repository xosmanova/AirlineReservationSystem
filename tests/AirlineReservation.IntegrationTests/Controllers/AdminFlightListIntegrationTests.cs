using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Identity;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Infrastructure.Identity.Entities;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

/// <summary>
/// B-17: the full flight list (/flights/all) is admin-only; the admin panel reads the paged
/// /flights/admin, which filters, sorts and pages in the database.
/// Seed: 15 GYD->IST flights (Azerbaijan Airlines). J2-101 08:00Z, J2-104..J2-115 every 10 min from 08:40Z,
/// J2-102 10:00Z (Delayed), J2-103 12:00Z (Cancelled).
/// </summary>
public class AdminFlightListIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public AdminFlightListIntegrationTests(CustomWebApplicationFactory factory)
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

    [Theory]
    [InlineData("/api/v1/flights/all")]
    [InlineData("/api/v1/flights/admin")]
    public async Task FullAndAdminFlightLists_Anonymous_Return401(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/flights/all")]
    [InlineData("/api/v1/flights/admin")]
    public async Task FullAndAdminFlightLists_Customer_Return403(string url)
    {
        using var customer = await CreateCustomerClientAsync();

        var response = await customer.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task FullFlightList_Admin_StillReturnsEveryFlight()
    {
        using var admin = await CreateAdminClientAsync();

        var result = await admin.GetFromJsonAsync<ApiResponse<List<FlightDto>>>("/api/v1/flights/all", JsonOptions);

        Assert.Equal(15, result!.Data!.Count);
    }

    [Fact]
    public async Task AdminList_PagesInTheDatabase()
    {
        using var admin = await CreateAdminClientAsync();

        var page1 = await GetPageAsync(admin, "page=1&pageSize=4");
        var page4 = await GetPageAsync(admin, "page=4&pageSize=4");

        Assert.Equal(15, page1.TotalCount);
        Assert.Equal(4, page1.TotalPages);
        Assert.Equal(4, page1.Items.Count);
        Assert.Equal(3, page4.Items.Count);
        Assert.Empty(page1.Items.Select(f => f.Id).Intersect(page4.Items.Select(f => f.Id)));

        // Full details are kept for the admin (aircraft, seats, nested airports)
        var first = page1.Items[0];
        Assert.Equal("J2-101", first.FlightNumber);
        Assert.True(first.TotalSeats > 0);
        Assert.False(string.IsNullOrEmpty(first.AircraftModel));
    }

    [Fact]
    public async Task AdminList_SortsUpcomingSoonestFirst_ThenPastMostRecentFirst()
    {
        // 09:05Z: J2-101 and J2-104..J2-106 have departed; the rest are upcoming
        _factory.Clock.SetUtcNow(new DateTimeOffset(2026, 11, 10, 9, 5, 0, TimeSpan.Zero));
        using var admin = await CreateAdminClientAsync();

        var page = await GetPageAsync(admin, "page=1&pageSize=100");
        var now = new DateTime(2026, 11, 10, 9, 5, 0, DateTimeKind.Utc);

        var upcoming = page.Items.TakeWhile(f => f.DepartureTimeUtc >= now).ToList();
        var past = page.Items.Skip(upcoming.Count).ToList();

        Assert.Equal(11, upcoming.Count);
        Assert.Equal("J2-107", upcoming[0].FlightNumber);
        Assert.Equal("J2-103", upcoming[^1].FlightNumber);
        Assert.Equal(upcoming.OrderBy(f => f.DepartureTimeUtc).ThenBy(f => f.Id).Select(f => f.Id), upcoming.Select(f => f.Id));

        Assert.Equal(["J2-106", "J2-105", "J2-104", "J2-101"], past.Select(f => f.FlightNumber).ToArray());
    }

    [Fact]
    public async Task AdminList_FiltersByStatusSearchOriginAndDestination()
    {
        using var admin = await CreateAdminClientAsync();

        var delayed = await GetPageAsync(admin, "status=Delayed");
        Assert.Equal("J2-102", Assert.Single(delayed.Items).FlightNumber);

        var byNumber = await GetPageAsync(admin, "search=J2-11");
        Assert.Equal(6, byNumber.TotalCount); // J2-110..J2-115

        var byAirline = await GetPageAsync(admin, "search=Azerbaijan&pageSize=100");
        Assert.Equal(15, byAirline.TotalCount);

        var byCity = await GetPageAsync(admin, "search=Istanbul");
        Assert.Equal(15, byCity.TotalCount);

        var route = await GetPageAsync(admin, "origin=GYD&destination=IST");
        Assert.Equal(15, route.TotalCount);

        var reverseRoute = await GetPageAsync(admin, "origin=IST");
        Assert.Equal(0, reverseRoute.TotalCount);
        Assert.Empty(reverseRoute.Items);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("origin=GYDX")]
    public async Task AdminList_InvalidPaging_Returns400(string query)
    {
        using var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync($"/api/v1/flights/admin?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<PagedResult<FlightDto>> GetPageAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/v1/flights/admin?{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<FlightDto>>>(JsonOptions);
        return result!.Data!;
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
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return adminClient;
    }

    private async Task<HttpClient> CreateCustomerClientAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();

        var email = $"customer-{Guid.NewGuid():N}@example.com";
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

        var token = tokenService.GenerateToken(
            new TokenUserInfo(user.Id, user.Email!, user.FirstName, user.LastName, ["Customer"])).AccessToken;
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
