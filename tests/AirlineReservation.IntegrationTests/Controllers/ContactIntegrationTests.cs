using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Auth;
using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class ContactIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private const string Endpoint = "/api/v1/contact";

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ContactIntegrationTests(CustomWebApplicationFactory factory)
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

    private static CreateContactMessageDto ValidPayload(string message = "Rezervasiyamı başqa günə keçirmək istəyirəm.") => new()
    {
        Name = "  Nigar Həsənova ",
        Email = " Nigar.Hasanova@Mail.AZ ",
        Subject = ContactSubjects.Booking,
        Message = message
    };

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
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequestDto($"contact-{Guid.NewGuid():N}@airline.test", $"TestAuth!{Guid.NewGuid():N}aA1", "Murad", "Ismayilov"));

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var payload = await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);

        var customerClient = _factory.CreateClient();
        customerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.Data!.AccessToken);
        return customerClient;
    }

    /// <summary>Seeds messages directly; returns them in insertion order.</summary>
    private async Task<List<ContactMessage>> SeedMessagesAsync(params (bool IsRead, int MinutesAgo)[] specs)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = _factory.Clock.GetUtcNow().UtcDateTime;

        var messages = specs.Select((s, i) => new ContactMessage
        {
            Name = $"Göndərən {i + 1}",
            Email = $"sender{i + 1}@mail.az",
            Subject = ContactSubjects.Other,
            Message = $"Test mesajı nömrə {i + 1}.",
            IsRead = s.IsRead,
            CreatedAt = now.AddMinutes(-s.MinutesAgo)
        }).ToList();

        db.ContactMessages.AddRange(messages);
        await db.SaveChangesAsync();
        return messages;
    }

    // ---------- Public endpoint ----------

    [Fact]
    public async Task Create_Anonymous_ValidPayload_Returns201_AndStoresNormalizedMessage()
    {
        var response = await _client.PostAsJsonAsync(Endpoint, ValidPayload());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<ContactMessageReceiptDto>>(JsonOptions);
        Assert.True(payload!.Success);
        Assert.Equal(_factory.Clock.GetUtcNow().UtcDateTime, payload.Data!.CreatedAtUtc);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await db.ContactMessages.SingleAsync(m => m.Id == payload.Data.Id);
        Assert.Equal("Nigar Həsənova", saved.Name);
        Assert.Equal("nigar.hasanova@mail.az", saved.Email);
        Assert.Equal(ContactSubjects.Booking, saved.Subject);
        Assert.False(saved.IsRead);
        Assert.Equal(_factory.Clock.GetUtcNow().UtcDateTime, saved.CreatedAt);
    }

    [Fact]
    public async Task Create_InvalidPayload_Returns400_WithErrors_AndStoresNothing()
    {
        var response = await _client.PostAsJsonAsync(Endpoint, new CreateContactMessageDto
        {
            Name = "",
            Email = "not-an-email",
            Subject = "complaint",
            Message = "qısa"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.False(payload!.Success);
        Assert.NotNull(payload.Errors);
        Assert.True(payload.Errors!.Count >= 4);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await db.ContactMessages.CountAsync());
    }

    [Fact]
    public async Task Create_RateLimit_SixthRequestPerMinute_Returns429_WithoutAffectingOtherEndpoints()
    {
        // Own host with the production default (5 per minute per IP).
        using var limitedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:Contact:PermitLimit"] = "5",
                    ["RateLimiting:Contact:WindowSeconds"] = "60"
                });
            });
        });
        using var limitedClient = limitedFactory.CreateClient();

        for (var i = 1; i <= 5; i++)
        {
            var ok = await limitedClient.PostAsJsonAsync(Endpoint, ValidPayload($"Rate limit testi, mesaj {i}."));
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        }

        var rejected = await limitedClient.PostAsJsonAsync(Endpoint, ValidPayload("Rate limit testi, mesaj 6."));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.Contains("Retry-After"));
        var payload = await rejected.Content.ReadFromJsonAsync<ApiResponse>(JsonOptions);
        Assert.False(payload!.Success);
        Assert.Equal(429, payload.StatusCode);
        Assert.Contains("mesaj", payload.Message);
        Assert.DoesNotContain("login", payload.Message, StringComparison.OrdinalIgnoreCase);

        // The contact limit must not affect other endpoints.
        var airlines = await limitedClient.GetAsync("/api/v1/airlines");
        Assert.Equal(HttpStatusCode.OK, airlines.StatusCode);
    }

    // ---------- Admin endpoints: authorization ----------

    [Theory]
    [InlineData("GET", Endpoint)]
    [InlineData("GET", Endpoint + "/unread-count")]
    [InlineData("GET", Endpoint + "/1")]
    [InlineData("PUT", Endpoint + "/1/read")]
    [InlineData("DELETE", Endpoint + "/1")]
    public async Task AdminEndpoints_Anonymous_Return401(string method, string url)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", Endpoint)]
    [InlineData("GET", Endpoint + "/unread-count")]
    [InlineData("PUT", Endpoint + "/1/read")]
    [InlineData("DELETE", Endpoint + "/1")]
    public async Task AdminEndpoints_Customer_Return403(string method, string url)
    {
        var customer = await CreateCustomerClientAsync();
        var response = await customer.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ---------- Admin endpoints: behaviour ----------

    [Fact]
    public async Task List_UnreadOnly_PagesInDatabase_NewestFirst()
    {
        var seeded = await SeedMessagesAsync((false, 30), (true, 20), (false, 10), (false, 5));
        var admin = await CreateAdminClientAsync();

        var response = await admin.GetAsync($"{Endpoint}?unreadOnly=true&page=2&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<ContactMessageDto>>>(JsonOptions);
        var page = payload!.Data!;
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        // Unread, newest first: 5, 10, 30 min ago → page 2 holds the oldest one.
        var item = Assert.Single(page.Items);
        Assert.Equal(seeded[0].Id, item.Id);
        Assert.Equal(seeded[0].CreatedAt, item.CreatedAtUtc);
    }

    [Fact]
    public async Task List_InvalidPageSize_Returns400()
    {
        var admin = await CreateAdminClientAsync();
        var response = await admin.GetAsync($"{Endpoint}?pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_DoesNotMarkAsRead_MarkRead_Does_AndUnreadCountDrops()
    {
        var seeded = await SeedMessagesAsync((false, 10), (false, 5));
        var admin = await CreateAdminClientAsync();
        var id = seeded[0].Id;

        var detail = await admin.GetFromJsonAsync<ApiResponse<ContactMessageDto>>($"{Endpoint}/{id}", JsonOptions);
        Assert.False(detail!.Data!.IsRead);

        var countBefore = await admin.GetFromJsonAsync<ApiResponse<ContactUnreadCountDto>>($"{Endpoint}/unread-count", JsonOptions);
        Assert.Equal(2, countBefore!.Data!.UnreadCount);

        var markResponse = await admin.PutAsync($"{Endpoint}/{id}/read", null);
        Assert.Equal(HttpStatusCode.OK, markResponse.StatusCode);
        var marked = await markResponse.Content.ReadFromJsonAsync<ApiResponse<ContactMessageDto>>(JsonOptions);
        Assert.True(marked!.Data!.IsRead);
        Assert.Equal(_factory.Clock.GetUtcNow().UtcDateTime, marked.Data.ReadAtUtc);

        var countAfter = await admin.GetFromJsonAsync<ApiResponse<ContactUnreadCountDto>>($"{Endpoint}/unread-count", JsonOptions);
        Assert.Equal(1, countAfter!.Data!.UnreadCount);
    }

    [Fact]
    public async Task Delete_SoftDeletes_ThenNotFound()
    {
        var seeded = await SeedMessagesAsync((false, 10));
        var admin = await CreateAdminClientAsync();
        var id = seeded[0].Id;

        var deleteResponse = await admin.DeleteAsync($"{Endpoint}/{id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        var getResponse = await admin.GetAsync($"{Endpoint}/{id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

        var secondDelete = await admin.DeleteAsync($"{Endpoint}/{id}");
        Assert.Equal(HttpStatusCode.NotFound, secondDelete.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.ContactMessages.IgnoreQueryFilters().SingleAsync(m => m.Id == id);
        Assert.True(row.IsDeleted);
    }

    [Fact]
    public async Task MarkRead_Missing_Returns404()
    {
        var admin = await CreateAdminClientAsync();
        var response = await admin.PutAsync($"{Endpoint}/999999/read", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
