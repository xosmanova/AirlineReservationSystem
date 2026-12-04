using System.Net;
using System.Net.Http.Json;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Auth;
using AirlineReservation.Infrastructure.Identity.Entities;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Auth;

/// <summary>
/// B-30: failed passwords are counted per account (Identity lockout), independent of the per-IP
/// login rate limit. Defaults: 5 failures lock the account for 15 minutes.
/// </summary>
public class AccountLockoutIntegrationTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private const int MaxFailedAttempts = 5;

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AccountLockoutIntegrationTests(CustomWebApplicationFactory factory)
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

    private static string NewPassword() => $"Lockout!{Guid.NewGuid():N}aA1";

    private async Task<(string Email, string Password)> RegisterAsync()
    {
        var email = $"lockout-{Guid.NewGuid():N}@airline.test";
        var password = NewPassword();
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto(email, password, "Lock", "Out"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (email, password);
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto(email, password));

    [Fact]
    public async Task FiveWrongPasswords_LockTheAccount_EvenForTheRightPassword()
    {
        var (email, password) = await RegisterAsync();

        for (var i = 1; i < MaxFailedAttempts; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, NewPassword())).StatusCode);
        }

        // The 5th failure locks the account
        var lockingAttempt = await LoginAsync(email, NewPassword());
        Assert.Equal(HttpStatusCode.TooManyRequests, lockingAttempt.StatusCode);

        // The right password is refused while locked
        var correctWhileLocked = await LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.TooManyRequests, correctWhileLocked.StatusCode);
        var body = await correctWhileLocked.Content.ReadFromJsonAsync<ApiResponse>();
        Assert.False(body!.Success);
        Assert.Equal(429, body.StatusCode);
        Assert.Contains("locked", body.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ApiCodes.AccountLocked, body.Code);
    }

    [Fact]
    public async Task Lockout_IsPerAccount()
    {
        var (lockedEmail, _) = await RegisterAsync();
        var (otherEmail, otherPassword) = await RegisterAsync();

        for (var i = 0; i < MaxFailedAttempts; i++)
        {
            await LoginAsync(lockedEmail, NewPassword());
        }

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(otherEmail, otherPassword)).StatusCode);
    }

    [Fact]
    public async Task SuccessfulLogin_ResetsTheFailureCounter()
    {
        var (email, password) = await RegisterAsync();

        for (var round = 0; round < 2; round++)
        {
            for (var i = 1; i < MaxFailedAttempts; i++)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, NewPassword())).StatusCode);
            }

            // 4 failures, then success: the counter starts again, so 8 failures in total never lock
            Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, password)).StatusCode);
        }
    }

    [Fact]
    public async Task AfterTheLockoutEnds_TheRightPasswordWorksAgain()
    {
        var (email, password) = await RegisterAsync();
        for (var i = 0; i < MaxFailedAttempts; i++)
        {
            await LoginAsync(email, NewPassword());
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, (await LoginAsync(email, password)).StatusCode);

        // Simulate the lockout period passing
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await userManager.FindByEmailAsync(email);
            Assert.True(user!.LockoutEnd > DateTimeOffset.UtcNow);
            await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(-1));
        }

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, password)).StatusCode);
    }

    [Fact]
    public async Task UnknownEmail_IsStill401()
    {
        for (var i = 0; i < MaxFailedAttempts + 1; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("nobody@airline.test", NewPassword())).StatusCode);
        }
    }
}
