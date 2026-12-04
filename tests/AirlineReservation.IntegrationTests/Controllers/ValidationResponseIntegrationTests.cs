using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AirlineReservation.API.Extensions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

/// <summary>
/// B-15: model binding errors and FluentValidation errors share the ApiResponse shape,
/// with field names (camelCase JSON paths) kept in fieldErrors.
/// </summary>
public class ValidationResponseIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ValidationResponseIntegrationTests(CustomWebApplicationFactory factory)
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

    /// <summary>Asserts the common ApiResponse validation shape and returns fieldErrors.</summary>
    private static async Task<Dictionary<string, string[]>> AssertValidationResponseAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        // ApiResponse, not ProblemDetails
        Assert.False(root.TryGetProperty("title", out _));
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Equal(400, root.GetProperty("statusCode").GetInt32());
        Assert.Equal(ApiCodes.ValidationFailed, root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("message").GetString()));
        Assert.Equal(JsonValueKind.Array, root.GetProperty("errors").ValueKind);
        Assert.NotEqual(0, root.GetProperty("errors").GetArrayLength());

        return root.GetProperty("fieldErrors").Deserialize<Dictionary<string, string[]>>()!;
    }

    private async Task<HttpClient> CreateCustomerClientAsync()
    {
        var email = $"validation-{Guid.NewGuid():N}@airline.test";
        var register = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email, password = $"Valid!{Guid.NewGuid():N}aA1", firstName = "Val", lastName = "Idation" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var token = (await register.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("accessToken").GetString();

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task MalformedJson_ReturnsApiResponse_NotProblemDetails()
    {
        var response = await _client.PostAsync("/api/v1/auth/login", Json("""{"email": "a@b.c", "password": """));

        var fieldErrors = await AssertValidationResponseAsync(response);
        Assert.NotEmpty(fieldErrors);
    }

    [Fact]
    public async Task WrongJsonType_KeepsTheFieldName()
    {
        using var customer = await CreateCustomerClientAsync();

        var response = await customer.PostAsync(
            $"/api/v1/flights/{_factory.TestFlight1Id}/holds",
            Json("""{"seatIds": "not-a-list"}"""));

        var fieldErrors = await AssertValidationResponseAsync(response);
        Assert.Contains("seatIds", fieldErrors.Keys);
    }

    [Fact]
    public async Task FluentValidationErrors_KeepFieldNames()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email = "not-an-email", password = "short", firstName = "A", lastName = "B" });

        var fieldErrors = await AssertValidationResponseAsync(response);
        Assert.Contains("email", fieldErrors.Keys);
        Assert.Contains("password", fieldErrors.Keys);
    }

    [Fact]
    public async Task CommandsWrappingTheBody_ReportTheBodyFieldName()
    {
        // CreateReviewCommand validates Dto.Comment: the client sent "comment"
        using var customer = await CreateCustomerClientAsync();

        var response = await customer.PostAsJsonAsync(
            "/api/v1/reviews",
            new { passengerName = "Test", rating = 9, comment = "" });

        // Without a booking the handler would refuse with 403; validation runs first
        var fieldErrors = await AssertValidationResponseAsync(response);
        Assert.Contains("rating", fieldErrors.Keys);
        Assert.Contains("comment", fieldErrors.Keys);
        Assert.DoesNotContain(fieldErrors.Keys, k => k.StartsWith("dto", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CheckoutPassengerErrors_UseASinglePassengerPrefix()
    {
        using var customer = await CreateCustomerClientAsync();

        var response = await customer.PostAsJsonAsync("/api/v1/bookings/checkout", new
        {
            flightId = _factory.TestFlight1Id,
            passengers = new[]
            {
                new { firstName = "123", lastName = "Aliyev", passportNumber = "C00000001", dateOfBirth = "1995-05-20T00:00:00Z", seatId = 1, mealOption = "Lobster" }
            },
            contact = new { email = "a@b.az", phoneNumber = "+994501234567" },
            card = new { cardNumber = "4111111111111111", cardHolderName = "A", expiryMonthYear = "12/30", cvv = "123" }
        });

        var fieldErrors = await AssertValidationResponseAsync(response);
        Assert.Contains("passengers[0].firstName", fieldErrors.Keys);
        Assert.Contains("passengers[0].mealOption", fieldErrors.Keys);
        Assert.DoesNotContain(fieldErrors.Keys, k => k.Contains("passengers[0].passengers", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Passengers[0].FirstName", "passengers[0].firstName")]
    [InlineData("Contact.Email", "contact.email")]
    [InlineData("$.passengers[0].seatId", "passengers[0].seatId")]
    [InlineData("Dto.Comment", "comment")]
    [InlineData("$", "body")]
    [InlineData("", "body")]
    [InlineData("Email", "email")]
    public void ToFieldName_MapsToTheRequestJsonPath(string key, string expected) =>
        Assert.Equal(expected, ValidationResponseExtensions.ToFieldName(key));

    [Fact]
    public void FromModelState_MergesKeysThatMapToTheSameField()
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("$.email", "Bad JSON value.");
        modelState.AddModelError("Email", "Email is required.");

        var response = ValidationResponseExtensions.FromModelState(modelState);

        // ModelStateDictionary does not keep insertion order
        Assert.Equal(["Bad JSON value.", "Email is required."], response.FieldErrors!["email"].Order());
        Assert.Equal(2, response.Errors!.Count);
        Assert.Equal(ApiCodes.ValidationFailed, response.Code);
    }
}
