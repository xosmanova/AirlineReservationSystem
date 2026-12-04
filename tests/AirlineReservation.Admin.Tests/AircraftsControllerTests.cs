using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class AircraftsControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public object? GetResponse { get; set; }
        public object? PostResponse { get; set; }
        public object? PutResponse { get; set; }
        public ApiResponse? DeleteResponse { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            if (endpoint.Contains("/api/v1/airlines") && GetResponse is Tuple<object, object> multiResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(multiResponse.Item2 as ApiResponse<T>);
            }

            if (GetResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }

            if (GetResponse is Tuple<object, object> tuple && tuple.Item1 is ApiResponse<T> firstResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(firstResponse);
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

    private static AircraftsController CreateController(IApiClient apiClient, out TempDataDictionary tempData)
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new EmptyTempDataProvider();
        tempData = new TempDataDictionary(httpContext, tempDataProvider);

        var logger = LoggerFactory.Create(_ => { }).CreateLogger<AircraftsController>();
        var controller = new AircraftsController(apiClient, logger)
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
    public async Task Index_ReturnsViewWithFilteredAircraft_WhenSearchProvided()
    {
        // Arrange
        var mockPlanes = new List<AircraftItemViewModel>
        {
            new() { Id = 1, Model = "Airbus A320-200", TailNumber = "4K-AZ01", TotalSeats = 156, AirlineId = 1, AirlineName = "AZAL", AirlineCode = "J2" },
            new() { Id = 2, Model = "Boeing 737-800", TailNumber = "TC-JHK", TotalSeats = 162, AirlineId = 2, AirlineName = "THY", AirlineCode = "TK" }
        };

        var mockAirlines = new List<AirlineItemViewModel>
        {
            new() { Id = 1, Code = "J2", Name = "AZAL" },
            new() { Id = 2, Code = "TK", Name = "THY" }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<List<AircraftItemViewModel>>(true, "Found", mockPlanes, 200),
                new ApiResponse<List<AirlineItemViewModel>>(true, "Found", mockAirlines, 200)
            )
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Index(search: "Boeing", airlineId: null, page: 1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<AircraftsIndexViewModel>(result.Model);
        Assert.Single(model.Aircrafts);
        Assert.Equal("TC-JHK", model.Aircrafts[0].TailNumber);
    }

    [Fact]
    public async Task Create_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var newPlane = new AircraftItemViewModel { Id = 10, Model = "Airbus A321", TailNumber = "4K-AZ09", TotalSeats = 186, AirlineId = 1 };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AircraftItemViewModel>(true, "Created", newPlane, 201)
        };

        var controller = CreateController(fakeClient, out var tempData);
        var viewModel = new CreateAircraftViewModel
        {
            Model = "Airbus A321",
            TailNumber = "4k-az09",
            AirlineId = 1,
            TotalRows = 25,
            LayoutType = "NarrowBody"
        };

        // Act
        var result = await controller.Create(viewModel) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AircraftsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
    }

    [Fact]
    public async Task Create_Post_ReturnsViewWithModelError_WhenApiFails()
    {
        // Arrange
        var mockAirlines = new List<AirlineItemViewModel> { new() { Id = 1, Code = "J2", Name = "AZAL" } };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<AircraftItemViewModel>(false, "Quyruq nömrəsi artıq mövcuddur.", null, 409),
            GetResponse = new ApiResponse<List<AirlineItemViewModel>>(true, "Found", mockAirlines, 200)
        };

        var controller = CreateController(fakeClient, out _);
        var viewModel = new CreateAircraftViewModel
        {
            Model = "Airbus A320",
            TailNumber = "4K-AZ01",
            AirlineId = 1,
            TotalRows = 25
        };

        // Act
        var result = await controller.Create(viewModel) as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Quyruq nömrəsi artıq mövcuddur.", controller.ModelState[string.Empty]?.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Edit_Get_ReturnsView_WhenAircraftExists()
    {
        // Arrange
        var existing = new AircraftItemViewModel { Id = 3, Model = "Boeing 777", TailNumber = "A6-EPA", TotalSeats = 360, AirlineId = 3 };
        var mockAirlines = new List<AirlineItemViewModel> { new() { Id = 3, Code = "EK", Name = "Emirates" } };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<AircraftItemViewModel>(true, "Success", existing, 200),
                new ApiResponse<List<AirlineItemViewModel>>(true, "Success", mockAirlines, 200)
            )
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Edit(3) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<EditAircraftViewModel>(result.Model);
        Assert.Equal("A6-EPA", model.TailNumber);
        Assert.Equal("Boeing 777", model.Model);
    }

    [Fact]
    public async Task Delete_Post_SetsErrorMessage_WhenApiReturnsConflict()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            DeleteResponse = new ApiResponse { Success = false, Message = "Bu təyyarəyə bağlı aktiv uçuş cədvəli mövcuddur.", StatusCode = 409 }
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.Delete(1) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AircraftsController.Index), result.ActionName);
        Assert.Equal("Bu təyyarəyə bağlı aktiv uçuş cədvəli mövcuddur.", tempData["Error"]);
    }

    [Fact]
    public async Task SeatTemplate_Get_ReturnsView_WhenAircraftExists()
    {
        // Arrange
        var template = new AircraftSeatTemplateViewModel
        {
            AircraftId = 1,
            Model = "Airbus A320",
            TailNumber = "4K-AZ01",
            TotalSeats = 2,
            Seats = new List<SeatTemplateItemViewModel>
            {
                new() { Id = 1, SeatNumber = "1A", RowNumber = 1, ColumnLetter = "A", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
                new() { Id = 2, SeatNumber = "1B", RowNumber = 1, ColumnLetter = "B", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m }
            }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<AircraftSeatTemplateViewModel>(true, "Success", template, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.SeatTemplate(1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<AircraftSeatTemplateViewModel>(result.Model);
        Assert.Equal(1, model.AircraftId);
        Assert.Equal("4K-AZ01", model.TailNumber);
        Assert.Equal(2, model.Seats.Count);
    }

    [Fact]
    public async Task UpdateRowSeats_Post_RedirectsToSeatTemplate_WithSuccess()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PutResponse = new ApiResponse<bool>(true, "Sıra oturacaqları uğurla yeniləndi.", true, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);

        var viewModel = new UpdateRowSeatsViewModel
        {
            AircraftId = 1,
            FromRow = 1,
            ToRow = 5,
            SeatClass = SeatClass.PremiumEconomy,
            BasePriceMultiplier = 1.5m
        };

        // Act
        var result = await controller.UpdateRowSeats(viewModel) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AircraftsController.SeatTemplate), result.ActionName);
        Assert.Equal("Sıra oturacaqları uğurla yeniləndi.", tempData["Success"]);
    }

    [Fact]
    public async Task UpdateSingleSeat_Post_RedirectsToSeatTemplate_WithSuccess()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PutResponse = new ApiResponse<bool>(true, "Oturacaq konfiqurasiyası uğurla yeniləndi.", true, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);

        var viewModel = new UpdateSingleSeatViewModel
        {
            AircraftId = 1,
            SeatId = 10,
            SeatClass = SeatClass.First,
            BasePriceMultiplier = 4.0m,
            IsExitRow = true
        };

        // Act
        var result = await controller.UpdateSingleSeat(viewModel) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(AircraftsController.SeatTemplate), result.ActionName);
        Assert.Equal("Oturacaq konfiqurasiyası uğurla yeniləndi.", tempData["Success"]);
    }
}
