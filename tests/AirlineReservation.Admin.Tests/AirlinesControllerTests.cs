using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class AirlinesControllerTests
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

    private static AirlinesController CreateController(IApiClient apiClient, out TempDataDictionary tempData)
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new EmptyTempDataProvider();
        tempData = new TempDataDictionary(httpContext, tempDataProvider);

        var logger = LoggerFactory.Create(_ => { }).CreateLogger<AirlinesController>();
        var controller = new AirlinesController(apiClient, logger)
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
    public async Task Index_ReturnsViewWithFilteredAirlines_WhenSearchProvided()
    {
        // Arrange
        var mockAirlines = new List<AirlineItemViewModel>
        {
            new() { Id = 1, Code = "J2", Name = "Azerbaijan Airlines" },
            new() { Id = 2, Code = "TK", Name = "Turkish Airlines" },
            new() { Id = 3, Code = "EK", Name = "Emirates" }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<List<AirlineItemViewModel>>(true, "Found", mockAirlines, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Index(search: "Turk", page: 1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<AirlinesIndexViewModel>(result.Model);
        Assert.Single(model.Airlines);
        Assert.Equal("TK", model.Airlines[0].Code);
        Assert.Equal(1, model.Pagination.TotalItems);
    }

    [Fact]
    public async Task Create_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var newAirline = new AirlineItemViewModel { Id = 10, Code = "LH", Name = "Lufthansa" };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AirlineItemViewModel>(true, "Created", newAirline, 201)
        };

        var controller = CreateController(fakeClient, out var tempData);
        var model = new CreateAirlineViewModel
        {
            Code = "lh",
            Name = "Lufthansa"
        };

        // Act
        var result = await controller.Create(model) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AirlinesController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
    }

    [Fact]
    public async Task Create_Post_ReturnsViewWithModelError_WhenApiFails()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AirlineItemViewModel>(false, "Aviaşirkət kodu artıq mövcuddur.", null, 409)
        };

        var controller = CreateController(fakeClient, out _);
        var model = new CreateAirlineViewModel
        {
            Code = "J2",
            Name = "Duplicate Airline"
        };

        // Act
        var result = await controller.Create(model) as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Aviaşirkət kodu artıq mövcuddur.", controller.ModelState[string.Empty]?.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Edit_Get_ReturnsView_WhenAirlineExists()
    {
        // Arrange
        var existing = new AirlineItemViewModel { Id = 5, Code = "PC", Name = "Pegasus Airlines" };
        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<AirlineItemViewModel>(true, "Success", existing, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Edit(5) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<EditAirlineViewModel>(result.Model);
        Assert.Equal("PC", model.Code);
        Assert.Equal("Pegasus Airlines", model.Name);
    }

    [Fact]
    public async Task Delete_Post_SetsErrorMessage_WhenApiReturnsConflict()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            DeleteResponse = new ApiResponse { Success = false, Message = "Bu aviaşirkətə bağlı uçuş cədvəli mövcuddur.", StatusCode = 409 }
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.Delete(1) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AirlinesController.Index), result.ActionName);
        Assert.Equal("Bu aviaşirkətə bağlı uçuş cədvəli mövcuddur.", tempData["Error"]);
    }
}
