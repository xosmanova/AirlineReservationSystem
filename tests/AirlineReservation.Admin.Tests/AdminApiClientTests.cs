using System.Net;
using System.Security.Claims;
using AirlineReservation.Admin.Handlers;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineReservation.Admin.Tests;

public enum DemoFlightStatus
{
    Scheduled,
    Delayed,
    Cancelled
}

public class DemoFlightModel
{
    public int Id { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public DemoFlightStatus Status { get; set; }
}

public class AdminApiClientTests
{
    [Fact]
    public async Task JwtDelegatingHandler_AttachesBearerToken_WhenUserIsAuthenticated()
    {
        // Arrange
        var expectedToken = "mock.jwt.token.12345";
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "admin@airline.test"),
            new(ClaimTypes.Role, "Admin"),
            new("jwt_token", expectedToken)
        };
        var identity = new ClaimsIdentity(claims, "Cookie");
        var principal = new ClaimsPrincipal(identity);

        var httpContext = new DefaultHttpContext { User = principal };
        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        var testHandler = new TestCaptureHandler();
        var jwtHandler = new JwtDelegatingHandler(httpContextAccessor)
        {
            InnerHandler = testHandler
        };

        var client = new HttpClient(jwtHandler)
        {
            BaseAddress = new Uri("http://localhost:5000")
        };

        // Act
        await client.GetAsync("/api/v1/test");

        // Assert
        Assert.NotNull(testHandler.LastRequest);
        Assert.NotNull(testHandler.LastRequest.Headers.Authorization);
        Assert.Equal("Bearer", testHandler.LastRequest.Headers.Authorization.Scheme);
        Assert.Equal(expectedToken, testHandler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task JwtDelegatingHandler_DoesNotAttachToken_WhenUserNotAuthenticated()
    {
        // Arrange
        var httpContext = new DefaultHttpContext(); // No user
        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        var testHandler = new TestCaptureHandler();
        var jwtHandler = new JwtDelegatingHandler(httpContextAccessor)
        {
            InnerHandler = testHandler
        };

        var client = new HttpClient(jwtHandler)
        {
            BaseAddress = new Uri("http://localhost:5000")
        };

        // Act
        await client.GetAsync("/api/v1/test");

        // Assert
        Assert.NotNull(testHandler.LastRequest);
        Assert.Null(testHandler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task ApiClient_DeserializesEnumAsString_Successfully()
    {
        // Arrange: API sends status as string ("Scheduled"), matching backend JsonStringEnumConverter
        var mockResponseJson = """
        {
            "success": true,
            "message": "Flight loaded successfully",
            "statusCode": 200,
            "data": {
                "id": 101,
                "flightNumber": "J2-101",
                "status": "Scheduled"
            }
        }
        """;

        var mockHttpHandler = new TestResponseHandler(mockResponseJson, HttpStatusCode.OK);
        var httpClient = new HttpClient(mockHttpHandler)
        {
            BaseAddress = new Uri("http://localhost:5000")
        };

        var apiClient = new ApiClient(httpClient, NullLogger<ApiClient>.Instance);

        // Act
        var result = await apiClient.GetAsync<DemoFlightModel>("/api/v1/flights/101");

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(101, result.Data.Id);
        Assert.Equal("J2-101", result.Data.FlightNumber);
        Assert.Equal(DemoFlightStatus.Scheduled, result.Data.Status);
    }

    private class TestCaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private class TestResponseHandler : HttpMessageHandler
    {
        private readonly string _responseContent;
        private readonly HttpStatusCode _statusCode;

        public TestResponseHandler(string responseContent, HttpStatusCode statusCode)
        {
            _responseContent = responseContent;
            _statusCode = statusCode;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_responseContent, System.Text.Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }
}
