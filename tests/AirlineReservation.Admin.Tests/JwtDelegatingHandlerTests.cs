namespace AirlineReservation.Admin.Tests;

using System.Net;
using System.Security.Claims;
using AirlineReservation.Admin.Handlers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class JwtDelegatingHandlerTests
{
    private class TestHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public HttpStatusCode StatusCodeToReturn { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(StatusCodeToReturn));
        }
    }

    private class FakeAuthenticationService : IAuthenticationService
    {
        public bool SignedOut { get; private set; }
        public string? SignedOutScheme { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignedOut = true;
            SignedOutScheme = scheme;
            return Task.CompletedTask;
        }
    }

    private class FakeHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    [Fact]
    public async Task SendAsync_AttachesBearerToken_WhenUserHasJwtTokenClaim()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "Admin User"),
            new("jwt_token", "sample-valid-jwt-token-xyz")
        };
        var identity = new ClaimsIdentity(claims, "Cookies");
        var principal = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = principal };

        var accessor = new FakeHttpContextAccessor { HttpContext = httpContext };

        var innerHandler = new TestHttpMessageHandler();
        var delegatingHandler = new JwtDelegatingHandler(accessor)
        {
            InnerHandler = innerHandler
        };

        var client = new HttpClient(delegatingHandler);

        // Act
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/v1/auth/admin-check");
        await client.SendAsync(request);

        // Assert
        Assert.NotNull(innerHandler.LastRequest);
        Assert.NotNull(innerHandler.LastRequest.Headers.Authorization);
        Assert.Equal("Bearer", innerHandler.LastRequest.Headers.Authorization.Scheme);
        Assert.Equal("sample-valid-jwt-token-xyz", innerHandler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task SendAsync_DoesNotAttachBearerToken_WhenNoJwtTokenClaimExists()
    {
        // Arrange
        var identity = new ClaimsIdentity(); // Unauthenticated
        var principal = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = principal };

        var accessor = new FakeHttpContextAccessor { HttpContext = httpContext };

        var innerHandler = new TestHttpMessageHandler();
        var delegatingHandler = new JwtDelegatingHandler(accessor)
        {
            InnerHandler = innerHandler
        };

        var client = new HttpClient(delegatingHandler);

        // Act
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/v1/public-endpoint");
        await client.SendAsync(request);

        // Assert
        Assert.NotNull(innerHandler.LastRequest);
        Assert.Null(innerHandler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task SendAsync_DoesNotAttachBearerToken_WhenHttpContextIsNull()
    {
        // Arrange
        var accessor = new FakeHttpContextAccessor { HttpContext = null };

        var innerHandler = new TestHttpMessageHandler();
        var delegatingHandler = new JwtDelegatingHandler(accessor)
        {
            InnerHandler = innerHandler
        };

        var client = new HttpClient(delegatingHandler);

        // Act
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/v1/public-endpoint");
        await client.SendAsync(request);

        // Assert
        Assert.NotNull(innerHandler.LastRequest);
        Assert.Null(innerHandler.LastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task SendAsync_SignsOutCookie_WhenApiReturnsUnauthorized()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, "Admin User"),
            new("jwt_token", "expired-jwt-token")
        };
        var identity = new ClaimsIdentity(claims, "Cookies");
        var principal = new ClaimsPrincipal(identity);

        var authService = new FakeAuthenticationService();
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddSingleton<Microsoft.AspNetCore.Authentication.IAuthenticationService>(authService);

        var httpContext = new DefaultHttpContext
        {
            User = principal,
            RequestServices = services.BuildServiceProvider()
        };

        var accessor = new FakeHttpContextAccessor { HttpContext = httpContext };
        var innerHandler = new TestHttpMessageHandler { StatusCodeToReturn = HttpStatusCode.Unauthorized };
        var delegatingHandler = new JwtDelegatingHandler(accessor) { InnerHandler = innerHandler };
        var client = new HttpClient(delegatingHandler);

        // Act
        var response = await client.GetAsync("http://localhost:5000/api/v1/bookings");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(authService.SignedOut);
    }
}
