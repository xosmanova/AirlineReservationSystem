using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class FlightsControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public object? GetResponse { get; set; }
        public object? PostResponse { get; set; }
        public object? PutResponse { get; set; }
        public ApiResponse? DeleteResponse { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            if (endpoint.Contains("/api/v1/airports/all") && GetResponse is Tuple<object, object> tuple)
            {
                return Task.FromResult<ApiResponse<T>?>(tuple.Item2 as ApiResponse<T>);
            }

            if (GetResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }

            if (GetResponse is Tuple<object, object> t && t.Item1 is ApiResponse<T> firstResponse)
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

    private static FlightsController CreateController(IApiClient apiClient, out TempDataDictionary tempData)
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new EmptyTempDataProvider();
        tempData = new TempDataDictionary(httpContext, tempDataProvider);

        var logger = LoggerFactory.Create(_ => { }).CreateLogger<FlightsController>();
        var controller = new FlightsController(apiClient, logger)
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
    public async Task Index_ReturnsViewWithFilteredFlights_WhenOriginProvided()
    {
        // Arrange
        var mockFlights = new List<FlightItemViewModel>
        {
            new() { Id = 1, FlightNumber = "J2-075", DepartureAirportIata = "GYD", ArrivalAirportIata = "IST", Status = FlightStatus.Scheduled },
            new() { Id = 2, FlightNumber = "TK-338", DepartureAirportIata = "IST", ArrivalAirportIata = "GYD", Status = FlightStatus.Scheduled }
        };

        var mockAirports = new List<AirportItemViewModel>
        {
            new() { Id = 1, IataCode = "GYD", City = "Baku" },
            new() { Id = 2, IataCode = "IST", City = "Istanbul" }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<List<FlightItemViewModel>>(true, "Found", mockFlights, 200),
                new ApiResponse<List<AirportItemViewModel>>(true, "Found", mockAirports, 200)
            )
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Index(search: null, origin: "GYD", destination: null, status: null, page: 1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<FlightsIndexViewModel>(result.Model);
        Assert.Single(model.Flights);
        Assert.Equal("J2-075", model.Flights[0].FlightNumber);
    }

    [Fact]
    public async Task Create_Post_RejectsIdenticalAirports()
    {
        // Arrange
        var fakeClient = new FakeApiClient();
        var controller = CreateController(fakeClient, out _);

        var viewModel = new CreateFlightViewModel
        {
            FlightNumber = "J2-999",
            AirlineId = 1,
            AircraftId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 1, // Same as departure!
            DepartureTime = DateTime.UtcNow.AddDays(1),
            ArrivalTime = DateTime.UtcNow.AddDays(1).AddHours(3),
            BasePrice = 200
        };

        // Act
        var result = await controller.Create(viewModel) as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(viewModel.ArrivalAirportId)));
    }

    [Fact]
    public async Task Create_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var createdFlight = new FlightItemViewModel { Id = 10, FlightNumber = "J2-101" };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<FlightItemViewModel>(true, "Created", createdFlight, 201)
        };

        var controller = CreateController(fakeClient, out var tempData);
        var viewModel = new CreateFlightViewModel
        {
            FlightNumber = "J2-101",
            AirlineId = 1,
            AircraftId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 2,
            DepartureTime = DateTime.UtcNow.AddDays(1),
            ArrivalTime = DateTime.UtcNow.AddDays(1).AddHours(3),
            BasePrice = 250
        };

        // Act
        var result = await controller.Create(viewModel) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(FlightsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
    }

    [Fact]
    public async Task UpdateStatus_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var updatedFlight = new FlightItemViewModel { Id = 5, Status = FlightStatus.Delayed };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<FlightItemViewModel>(true, "Updated", updatedFlight, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.UpdateStatus(5, FlightStatus.Delayed) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(FlightsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
    }

    [Fact]
    public async Task Cancel_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var resultDto = new FlightCancellationResultViewModel
        {
            FlightId = 10,
            FlightNumber = "J2-075",
            CancelledBookingsCount = 3,
            TotalRefundedAmount = 750m
        };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<FlightCancellationResultViewModel>(true, "Reys ləğv edildi və bütün biletlər 100% qaytarıldı.", resultDto, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.Cancel(10) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(FlightsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
        Assert.Contains("100% qaytarıldı", tempData["Success"]!.ToString());
    }

    [Fact]
    public async Task Cancel_Post_SetsErrorMessage_OnFailure()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<FlightCancellationResultViewModel>(false, "Reys artıq ləğv edilib.", null, 409)
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.Cancel(10) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(FlightsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Error"));
        Assert.Equal("Reys artıq ləğv edilib.", tempData["Error"]!.ToString());
    }

    [Fact]
    public async Task BulkCreate_Get_ReturnsViewWithLookups()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            GetResponse = new Tuple<object, object>(
                new ApiResponse<IReadOnlyList<AirlineItemViewModel>>(true, "OK", new List<AirlineItemViewModel>(), 200),
                new ApiResponse<IReadOnlyList<AirportItemViewModel>>(true, "OK", new List<AirportItemViewModel>(), 200)
            )
        };
        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.BulkCreate() as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.IsType<BulkCreateFlightsViewModel>(result.Model);
    }

    [Fact]
    public async Task BulkCreate_Post_RedirectsToIndex_OnSuccess()
    {
        // Arrange
        var resultDto = new BulkCreateFlightsResultViewModel
        {
            TotalRequestedDates = 4,
            CreatedFlightsCount = 4,
            SkippedConflictsCount = 0
        };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<BulkCreateFlightsResultViewModel>(true, "4 reys əlavə edildi.", resultDto, 201)
        };
        var controller = CreateController(fakeClient, out var tempData);

        var viewModel = new BulkCreateFlightsViewModel
        {
            FlightNumber = "J2-333",
            AirlineId = 1,
            AircraftId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 2,
            DepartureTimeOfDay = new TimeSpan(8, 0, 0),
            DurationMinutes = 150,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2026, 12, 4),
            BasePrice = 180m
        };

        // Act
        var result = await controller.BulkCreate(viewModel) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(FlightsController.Index), result.ActionName);
        Assert.True(tempData.ContainsKey("Success"));
        Assert.Contains("4 reys əlavə edildi", tempData["Success"]!.ToString());
    }
}
