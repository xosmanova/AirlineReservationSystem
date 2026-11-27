using System.Security.Claims;
using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Auth;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Admin.Tests;

public class AccountControllerTests
{
    [Fact]
    public async Task Login_Post_RejectsNonAdminUser_WhenRoleIsNotAdmin()
    {
        // Arrange
        var mockApiClient = new MockApiClient
        {
            PostResult = new ApiResponse<AuthResponseDto>(
                true,
                "Login successful",
                new AuthResponseDto
                {
                    AccessToken = "token.customer",
                    User = new AuthUserDto
                    {
                        Id = Guid.NewGuid(),
                        Email = "customer@example.com",
                        FirstName = "Ali",
                        LastName = "Mammadov",
                        Roles = new List<string> { "Customer" } // Not Admin!
                    }
                },
                200)
        };

        var controller = CreateController(mockApiClient);

        var model = new LoginViewModel
        {
            Email = "customer@example.com",
            Password = "Password123!"
        };

        // Act
        var result = await controller.Login(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(controller.ModelState.Values, v => v.Errors.Any(e => e.ErrorMessage.Contains("Yalnız Admin")));
    }

    [Fact]
    public async Task Login_Post_ReturnsModelError_WhenApiReturnsFailure()
    {
        // Arrange
        var mockApiClient = new MockApiClient
        {
            PostResult = new ApiResponse<AuthResponseDto>(
                false,
                "E-poçt və ya şifrə yanlışdır.",
                null,
                400,
                new List<string> { "E-poçt və ya şifrə yanlışdır." })
        };

        var controller = CreateController(mockApiClient);

        var model = new LoginViewModel
        {
            Email = "wrong@airline.test",
            Password = "WrongPassword!"
        };

        // Act
        var result = await controller.Login(model);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(controller.ModelState.Values, v => v.Errors.Any(e => e.ErrorMessage.Contains("yanlışdır")));
    }

    private static AccountController CreateController(IApiClient apiClient)
    {
        var logger = new LoggerFactory().CreateLogger<AccountController>();
        var controller = new AccountController(apiClient, logger);

        var httpContext = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        controller.TempData = new TempDataDictionary(httpContext, new EmptyTempDataProvider());

        return controller;
    }

    private class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private class MockApiClient : IApiClient
    {
        public ApiResponse<AuthResponseDto>? PostResult { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
        {
            if (typeof(T) == typeof(AuthResponseDto))
            {
                return Task.FromResult(PostResult as ApiResponse<T>);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse?>(null);
    }
}
