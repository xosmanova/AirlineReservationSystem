using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Models.Seats;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class SeatInventoryControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public string? LastEndpoint { get; private set; }
        public object? GetResponse { get; set; }
        public Dictionary<string, object?> GetResponsesByEndpoint { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Func<string, bool>? ThrowOnGet { get; set; }
        public object? PostResponse { get; set; }
        public object? PutResponse { get; set; }
        public ApiResponse? DeleteResponse { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            LastEndpoint = endpoint;
            if (ThrowOnGet != null && ThrowOnGet(endpoint))
            {
                throw new HttpRequestException("Simulated catering API failure");
            }

            if (GetResponsesByEndpoint.TryGetValue(endpoint, out var mapped) && mapped is ApiResponse<T> mappedTyped)
            {
                return Task.FromResult<ApiResponse<T>?>(mappedTyped);
            }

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
            if (DeleteResponse is ApiResponse<T> typed)
            {
                return Task.FromResult<ApiResponse<T>?>(typed);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ApiResponse?>(DeleteResponse ?? new ApiResponse { Success = true });
        }
    }

    private static SeatInventoryController CreateController(FakeApiClient fakeClient, out TempDataDictionary tempData)
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new EmptyTempDataProvider();
        tempData = new TempDataDictionary(httpContext, tempDataProvider);

        var logger = LoggerFactory.Create(_ => { }).CreateLogger<SeatInventoryController>();
        var controller = new SeatInventoryController(fakeClient, logger)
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
    public async Task Index_ReturnsViewWithFlights()
    {
        // Arrange
        var flights = new List<FlightItemViewModel>
        {
            new() { Id = 1, FlightNumber = "J2-101", DepartureCity = "Baku", ArrivalCity = "Istanbul", TotalSeats = 180, DepartureTimeUtc = DateTime.UtcNow }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<List<FlightItemViewModel>>(true, "Success", flights, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Index(null, 1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal("/api/v1/flights/all", fakeClient.LastEndpoint);
        var model = Assert.IsType<FlightsIndexViewModel>(result.Model);
        Assert.Single(model.Flights);
        Assert.Equal("J2-101", model.Flights[0].FlightNumber);
    }

    [Fact]
    public async Task Flight_WhenFlightExists_ReturnsViewWithSeatInventory()
    {
        // Arrange
        var inventory = new FlightSeatInventoryViewModel
        {
            FlightId = 1,
            FlightNumber = "J2-101",
            TotalSeats = 100,
            AvailableSeatsCount = 80,
            OccupiedSeatsCount = 15,
            BlockedSeatsCount = 5,
            Rows = new List<SeatInventoryRowViewModel>
            {
                new()
                {
                    RowNumber = 1,
                    Seats = new List<SeatInventoryItemViewModel>
                    {
                        new() { Id = 1, SeatNumber = "1A", Status = SeatStatus.Occupied, PassengerName = "Elmir Qasımov", PnrCode = "AZ1122" },
                        new() { Id = 2, SeatNumber = "1B", Status = SeatStatus.Blocked, BlockReason = "VIP" }
                    }
                }
            }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<FlightSeatInventoryViewModel>(true, "Success", inventory, 200)
        };

        var controller = CreateController(fakeClient, out _);

        // Act
        var result = await controller.Flight(1) as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<FlightSeatInventoryViewModel>(result.Model);
        Assert.Equal(1, model.FlightId);
        Assert.Equal("J2-101", model.FlightNumber);
        Assert.Equal(15, model.OccupiedSeatsCount);
        Assert.Equal(5, model.BlockedSeatsCount);
        Assert.Equal("Elmir Qasımov", model.Rows[0].Seats[0].PassengerName);
    }

    [Fact]
    public async Task BlockSeat_CallsApiAndRedirectsToFlight_WithSuccess()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<int>(true, "Oturacaq uğurla bloklandı.", 1, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);
        var model = new BlockSeatViewModel { FlightId = 5, SeatId = 20, Reason = "Maintenance" };

        // Act
        var result = await controller.BlockSeat(model) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(SeatInventoryController.Flight), result.ActionName);
        Assert.Equal(5, result.RouteValues!["id"]);
        Assert.Equal("Oturacaq uğurla bloklandı.", tempData["Success"]);
    }

    [Fact]
    public async Task UnblockSeat_CallsApiAndRedirectsToFlight_WithSuccess()
    {
        // Arrange
        var fakeClient = new FakeApiClient
        {
            DeleteResponse = new ApiResponse { Success = true, Message = "Oturacaq blokdan çıxarıldı." }
        };

        var controller = CreateController(fakeClient, out var tempData);

        // Act
        var result = await controller.UnblockSeat(5, 20) as RedirectToActionResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(nameof(SeatInventoryController.Flight), result.ActionName);
        Assert.Equal(5, result.RouteValues!["id"]);
        Assert.Equal("Oturacaq blokdan çıxarıldı.", tempData["Success"]);
    }

    [Fact]
    public async Task Flight_WhenCateringApiFails_StillReturnsViewWithCateringLoadFailed()
    {
        var inventory = new FlightSeatInventoryViewModel
        {
            FlightId = 7,
            FlightNumber = "J2-707",
            TotalSeats = 100
        };

        var fakeClient = new FakeApiClient
        {
            ThrowOnGet = endpoint => endpoint.EndsWith("/catering", StringComparison.OrdinalIgnoreCase)
        };
        fakeClient.GetResponsesByEndpoint["/api/v1/flights/7/inventory"] =
            new ApiResponse<FlightSeatInventoryViewModel>(true, "Success", inventory, 200);

        var controller = CreateController(fakeClient, out _);

        var result = await controller.Flight(7) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<FlightSeatInventoryViewModel>(result.Model);
        Assert.Equal("J2-707", model.FlightNumber);
        Assert.True(model.CateringLoadFailed);
        Assert.Null(model.CateringReport);
    }

    [Fact]
    public async Task Flight_WhenCateringApiSucceeds_PopulatesCateringReport()
    {
        var inventory = new FlightSeatInventoryViewModel
        {
            FlightId = 8,
            FlightNumber = "J2-808",
            TotalSeats = 120
        };
        var report = new FlightCateringReportViewModel
        {
            FlightId = 8,
            FlightNumber = "J2-808",
            TotalActivePassengers = 3,
            ExtraMealRevenue = 33.00m,
            Meals = [new MealCateringItemViewModel { MealOption = "Vegetarian", Count = 1, UnitPrice = 18m, Revenue = 18m }]
        };

        var fakeClient = new FakeApiClient();
        fakeClient.GetResponsesByEndpoint["/api/v1/flights/8/inventory"] =
            new ApiResponse<FlightSeatInventoryViewModel>(true, "Success", inventory, 200);
        fakeClient.GetResponsesByEndpoint["/api/v1/flights/8/catering"] =
            new ApiResponse<FlightCateringReportViewModel>(true, "Success", report, 200);

        var controller = CreateController(fakeClient, out _);

        var result = await controller.Flight(8) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<FlightSeatInventoryViewModel>(result.Model);
        Assert.False(model.CateringLoadFailed);
        Assert.NotNull(model.CateringReport);
        Assert.Equal(3, model.CateringReport.TotalActivePassengers);
        Assert.Equal(33.00m, model.CateringReport.ExtraMealRevenue);
    }

    [Fact]
    public async Task Index_SortsUpcomingFlightsSoonestFirst_AndPastFlightsLast()
    {
        var flights = new List<FlightItemViewModel>
        {
            new() { Id = 1, FlightNumber = "PAST-1", DepartureTimeUtc = DateTime.UtcNow.AddDays(-2) },
            new() { Id = 2, FlightNumber = "NEXT-5D", DepartureTimeUtc = DateTime.UtcNow.AddDays(5) },
            new() { Id = 3, FlightNumber = "NEXT-1H", DepartureTimeUtc = DateTime.UtcNow.AddHours(1) }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<List<FlightItemViewModel>>(true, "OK", flights, 200)
        };

        var controller = CreateController(fakeClient, out _);

        var result = await controller.Index(null, 1) as ViewResult;
        var model = Assert.IsType<FlightsIndexViewModel>(result!.Model);

        Assert.Equal(["NEXT-1H", "NEXT-5D", "PAST-1"], model.Flights.Select(f => f.FlightNumber).ToArray());
    }
}
