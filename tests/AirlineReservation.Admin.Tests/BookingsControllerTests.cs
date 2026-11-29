using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Bookings;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class BookingsControllerTests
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

    private static (BookingsController Controller, FakeApiClient Client) CreateController(object? apiResponse = null)
    {
        var fakeClient = new FakeApiClient { ResponseToReturn = apiResponse };
        var logger = LoggerFactory.Create(builder => { }).CreateLogger<BookingsController>();
        var controller = new BookingsController(fakeClient, logger);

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
    public async Task Index_Returns_View_With_Paged_Bookings_When_Api_Succeeds()
    {
        // Arrange
        var pagedBookings = new PagedBookingsViewModel
        {
            Items =
            [
                new AdminBookingItemViewModel
                {
                    Id = 1,
                    PnrCode = "AZ78KD",
                    FlightNumber = "J2-101",
                    DepartureAirportCode = "GYD",
                    ArrivalAirportCode = "IST",
                    TotalAmount = 250m,
                    Status = "Confirmed",
                    PassengerCount = 1,
                    PassengerNames = "Ali Aliyev",
                    CreatedAtUtc = DateTime.UtcNow
                }
            ],
            TotalCount = 1,
            Page = 1,
            PageSize = 10
        };

        var apiResponse = new ApiResponse<PagedBookingsViewModel>(
            success: true,
            message: "Success",
            data: pagedBookings,
            statusCode: 200);

        var (controller, client) = CreateController(apiResponse);

        // Act
        var result = await controller.Index(
            search: "AZ78KD",
            status: "Confirmed",
            fromDate: new DateTime(2026, 11, 1),
            toDate: new DateTime(2026, 11, 28),
            page: 1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BookingsIndexViewModel>(viewResult.Model);

        Assert.Single(model.Bookings);
        Assert.Equal("AZ78KD", model.Bookings[0].PnrCode);
        Assert.Equal("AZ78KD", model.Search);
        Assert.Equal("Confirmed", model.Status);
        Assert.Equal(1, model.Pagination.TotalItems);
        Assert.Equal(1, model.Pagination.CurrentPage);

        // Verify query URL construction
        Assert.NotNull(client.LastEndpoint);
        Assert.Contains("/api/v1/bookings?", client.LastEndpoint);
        Assert.Contains("search=AZ78KD", client.LastEndpoint);
        Assert.Contains("status=Confirmed", client.LastEndpoint);
        Assert.Contains("fromDate=2026-11-01", client.LastEndpoint);
        Assert.Contains("toDate=2026-11-28", client.LastEndpoint);
        Assert.Contains("pageNumber=1", client.LastEndpoint);
        Assert.Contains("pageSize=10", client.LastEndpoint);
    }

    [Fact]
    public async Task Index_Sets_ErrorMessage_When_Api_Returns_Failure()
    {
        // Arrange
        var apiResponse = new ApiResponse<PagedBookingsViewModel>(
            success: false,
            message: "Xəta baş verdi",
            data: null,
            statusCode: 500);

        var (controller, _) = CreateController(apiResponse);

        // Act
        var result = await controller.Index(null, null, null, null, 1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BookingsIndexViewModel>(viewResult.Model);

        Assert.Empty(model.Bookings);
        Assert.Equal("Xəta baş verdi", controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task Index_Returns_Empty_ViewModel_When_Api_Returns_Null()
    {
        // Arrange
        var (controller, _) = CreateController(null);

        // Act
        var result = await controller.Index(null, null, null, null, 1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BookingsIndexViewModel>(viewResult.Model);

        Assert.Empty(model.Bookings);
        Assert.Equal(0, model.Pagination.TotalItems);
    }
}
