using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Routes;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class RoutesControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public object? GetResponse { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            if (GetResponse is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) => Task.FromResult<ApiResponse<T>?>(null);
        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) => Task.FromResult<ApiResponse<T>?>(null);
        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default) => Task.FromResult<ApiResponse<T>?>(null);
        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default) => Task.FromResult<ApiResponse?>(null);
    }

    [Fact]
    public async Task Index_ReturnsViewWithRoutes()
    {
        // Arrange
        var routes = new List<RouteItemViewModel>
        {
            new() { DepartureAirportIata = "GYD", ArrivalAirportIata = "IST", DepartureCity = "Baku", ArrivalCity = "Istanbul", FlightCount = 5, AveragePrice = 200m },
            new() { DepartureAirportIata = "GYD", ArrivalAirportIata = "DXB", DepartureCity = "Baku", ArrivalCity = "Dubai", FlightCount = 3, AveragePrice = 300m }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<IReadOnlyList<RouteItemViewModel>>(true, "OK", routes, 200)
        };
        var logger = LoggerFactory.Create(_ => { }).CreateLogger<RoutesController>();
        var controller = new RoutesController(fakeClient, logger);

        // Act
        var result = await controller.Index() as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<RoutesIndexViewModel>(result.Model);
        Assert.Equal(2, model.Routes.Count);
    }

    [Fact]
    public async Task Index_WithSearchTerm_FiltersRoutes()
    {
        // Arrange
        var routes = new List<RouteItemViewModel>
        {
            new() { DepartureAirportIata = "GYD", ArrivalAirportIata = "IST", DepartureCity = "Baku", ArrivalCity = "Istanbul", FlightCount = 5 },
            new() { DepartureAirportIata = "GYD", ArrivalAirportIata = "DXB", DepartureCity = "Baku", ArrivalCity = "Dubai", FlightCount = 3 }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<IReadOnlyList<RouteItemViewModel>>(true, "OK", routes, 200)
        };
        var logger = LoggerFactory.Create(_ => { }).CreateLogger<RoutesController>();
        var controller = new RoutesController(fakeClient, logger);

        // Act
        var result = await controller.Index(search: "Istanbul") as ViewResult;

        // Assert
        Assert.NotNull(result);
        var model = Assert.IsType<RoutesIndexViewModel>(result.Model);
        Assert.Single(model.Routes);
        Assert.Equal("IST", model.Routes[0].ArrivalAirportIata);
    }
}
