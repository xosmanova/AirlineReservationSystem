using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Dashboard;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class HomeControllerTests
{
    private class FakeApiClient : IApiClient
    {
        public string? LastEndpoint { get; private set; }
        public object? ResponseToReturn { get; set; }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            LastEndpoint = endpoint;
            if (ResponseToReturn is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse?>(null);
    }

    private static (HomeController Controller, FakeApiClient Client) CreateController(object? apiResponse = null)
    {
        var fakeClient = new FakeApiClient { ResponseToReturn = apiResponse };
        var logger = LoggerFactory.Create(builder => { }).CreateLogger<HomeController>();
        var controller = new HomeController(fakeClient, logger);

        var httpContext = new DefaultHttpContext();
        var tempData = new TempDataDictionary(httpContext, new EmptyTempDataProvider());
        controller.TempData = tempData;

        return (controller, fakeClient);
    }

    private class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task Index_Returns_View_With_DashboardViewModel_When_Api_Succeeds()
    {
        // Arrange
        var stats = new DashboardViewModel
        {
            TodayFlightsCount = 4,
            TotalTicketsSold = 45,
            TotalRevenue = 12500m,
            OccupancyPercentage = 75.5m,
            CancellationRate = 2.5m,
            AverageTicketPrice = 277.78m,
            TopRoutes =
            [
                new PopularRouteItemViewModel
                {
                    RouteName = "GYD ➔ IST",
                    RouteDescription = "Bakı ➔ İstanbul",
                    TicketsSold = 25,
                    TotalRevenue = 7500m
                }
            ],
            DailyRevenues =
            [
                new DailyRevenueItemViewModel
                {
                    Date = "2026-11-15",
                    Revenue = 1500m,
                    TicketCount = 5
                }
            ],
            FlightOccupancies =
            [
                new FlightOccupancyItemViewModel
                {
                    FlightId = 1,
                    FlightNumber = "J2-101",
                    Route = "GYD ➔ IST",
                    DepartureTimeUtc = DateTime.UtcNow.AddHours(2),
                    TotalSeats = 180,
                    BookedSeats = 140,
                    OccupancyPercentage = 77.8m
                }
            ]
        };

        var apiResponse = new ApiResponse<DashboardViewModel>(
            success: true,
            message: "Success",
            data: stats,
            statusCode: 200);

        var (controller, client) = CreateController(apiResponse);

        var fromDate = new DateTime(2026, 11, 1);
        var toDate = new DateTime(2026, 11, 29);

        // Act
        var result = await controller.Index(fromDate, toDate);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.Equal(4, model.TodayFlightsCount);
        Assert.Equal(45, model.TotalTicketsSold);
        Assert.Equal(12500m, model.TotalRevenue);
        Assert.Equal(75.5m, model.OccupancyPercentage);
        Assert.Equal(2.5m, model.CancellationRate);
        Assert.Equal(277.78m, model.AverageTicketPrice);
        Assert.Single(model.TopRoutes);
        Assert.Equal("GYD ➔ IST", model.TopRoutes[0].RouteName);
        Assert.Single(model.DailyRevenues);
        Assert.Equal("15.11", model.DailyRevenues[0].Label);
        Assert.Single(model.FlightOccupancies);
        Assert.Equal(fromDate, model.FromDate);
        Assert.Equal(toDate, model.ToDate);

        Assert.NotNull(client.LastEndpoint);
        Assert.Contains("/api/v1/dashboard/stats?", client.LastEndpoint);
        Assert.Contains("fromDate=2026-11-01", client.LastEndpoint);
        Assert.Contains("toDate=2026-11-29", client.LastEndpoint);
    }

    [Fact]
    public async Task Index_Without_Dates_Calls_Api_Without_QueryParams()
    {
        // Arrange
        var apiResponse = new ApiResponse<DashboardViewModel>(
            success: true,
            message: "Success",
            data: new DashboardViewModel { TodayFlightsCount = 2 },
            statusCode: 200);

        var (controller, client) = CreateController(apiResponse);

        // Act
        var result = await controller.Index(null, null);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.Equal(2, model.TodayFlightsCount);
        Assert.Equal("/api/v1/dashboard/stats", client.LastEndpoint);
    }

    [Fact]
    public async Task Index_Sets_ErrorMessage_When_Api_Returns_Failure()
    {
        // Arrange
        var apiResponse = new ApiResponse<DashboardViewModel>(
            success: false,
            message: "API error fetching stats",
            data: null,
            statusCode: 500);

        var (controller, _) = CreateController(apiResponse);

        // Act
        var result = await controller.Index(null, null);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.NotNull(model);
        Assert.Equal(0, model.TotalTicketsSold);
        Assert.Equal("API error fetching stats", controller.TempData["Error"]);
    }

    [Fact]
    public void FlightOccupancy_DepartureTimeBaku_Converts_From_Utc()
    {
        var item = new FlightOccupancyItemViewModel
        {
            DepartureTimeUtc = new DateTime(2026, 3, 15, 20, 30, 0, DateTimeKind.Utc)
        };

        // Bakı UTC+4 (yay vaxtı yoxdur) — gecə yarısını keçəndə tarix də dəyişməlidir.
        Assert.Equal(new DateTime(2026, 3, 16, 0, 30, 0), item.DepartureTimeBaku);
    }
}
