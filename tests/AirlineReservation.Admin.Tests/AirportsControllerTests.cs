using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class AirportsControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public object? GetResponse { get; set; }
        public object? PostResponse { get; set; }
        public object? PutResponse { get; set; }
        public ApiResponse? DeleteResponse { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            if (GetResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
        {
            if (PostResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
        {
            if (PutResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(DeleteResponse);
        }
    }

    private static AirportsController CreateController(IApiClient apiClient, out TempDataDictionary tempData)
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new EmptyTempDataProvider();
        tempData = new TempDataDictionary(httpContext, tempDataProvider);

        var logger = LoggerFactory.Create(_ => { }).CreateLogger<AirportsController>();
        var controller = new AirportsController(apiClient, logger)
        {
            TempData = tempData
        };

        return controller;
    }

    private class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task Index_ReturnsViewWithFilteredAirports_WhenSearchProvided()
    {
        // Arrange
        var mockAirports = new List<AirportItemViewModel>
        {
            new() { Id = 1, IataCode = "GYD", Name = "Heydar Aliyev International Airport", City = "Baku", Country = "Azerbaijan", Timezone = "UTC+4", Aliases = "Baku,Bakı" },
            new() { Id = 2, IataCode = "IST", Name = "Istanbul Airport", City = "Istanbul", Country = "Turkey", Timezone = "UTC+3", Aliases = "Istanbul,İstanbul" },
            new() { Id = 3, IataCode = "DXB", Name = "Dubai International Airport", City = "Dubai", Country = "UAE", Timezone = "UTC+4", Aliases = "Dubai,Dubay" }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<List<AirportItemViewModel>>(true, "Found", mockAirports, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Index(search: "Bakı", page: 1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<AirportsIndexViewModel>(result.Model);
        Assert.Single(model.Airports);
        Assert.Equal("GYD", model.Airports[0].IataCode);
        Assert.Equal(1, model.Pagination.TotalItems);
    }

    [Fact]
    public async Task Create_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var newAirport = new AirportItemViewModel { Id = 10, IataCode = "FRA", Name = "Frankfurt Airport", City = "Frankfurt", Country = "Germany", Timezone = "UTC+1" };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AirportItemViewModel>(true, "Created", newAirport, 201)
        };

        var controller = CreateController(fakeClient, out var tempData);
        var model = new CreateAirportViewModel
        {
            IataCode = "fra",
            Name = "Frankfurt Airport",
            City = "Frankfurt",
            Country = "Germany",
            TimeZone = "UTC+1"
        };

        // Act
        var result = await controller.Create(model) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AirportsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
    }

    [Fact]
    public async Task Create_Post_ReturnsViewWithModelError_WhenApiFails()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AirportItemViewModel>(false, "IATA kodu artıq mövcuddur.", null, 409)
        };

        var controller = CreateController(fakeClient, out _);
        var model = new CreateAirportViewModel
        {
            IataCode = "GYD",
            Name = "Duplicate Airport",
            City = "Baku",
            Country = "Azerbaijan",
            TimeZone = "UTC+4"
        };

        // Act
        var result = await controller.Create(model) as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("IATA kodu artıq mövcuddur.", controller.ModelState[string.Empty]?.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Edit_Get_ReturnsView_WhenAirportExists()
    {
        // Arrange
        var existing = new AirportItemViewModel { Id = 2, IataCode = "IST", Name = "Istanbul Airport", City = "Istanbul", Country = "Turkey", Timezone = "UTC+3" };
        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<AirportItemViewModel>(true, "Success", existing, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Edit(2) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<EditAirportViewModel>(result.Model);
        Assert.Equal("IST", model.IataCode);
        Assert.Equal("Istanbul", model.City);
    }

    [Fact]
    public async Task Delete_Post_SetsErrorMessage_WhenApiReturnsConflict()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            DeleteResponse = new ApiResponse { Success = false, Message = "Bu hava limanına bağlı aktiv uçuş cədvəli mövcuddur.", StatusCode = 409 }
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.Delete(1) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AirportsController.Index), result.ActionName);
        Assert.Equal("Bu hava limanına bağlı aktiv uçuş cədvəli mövcuddur.", tempData["Error"]);
    }
}
