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
        public object? PostResponseToReturn { get; set; }
        public Dictionary<string, object?> EndpointResponses { get; } = new();

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
        {
            LastEndpoint = endpoint;

            foreach (var kvp in EndpointResponses)
            {
                if (endpoint.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                {
                    if (kvp.Value is ApiResponse<T> typed)
                        return Task.FromResult<ApiResponse<T>?>(typed);
                }
            }

            if (ResponseToReturn is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
        {
            LastEndpoint = endpoint;
            if (PostResponseToReturn is ApiResponse<T> typedResponse)
            {
                return Task.FromResult<ApiResponse<T>?>(typedResponse);
            }
            return Task.FromResult<ApiResponse<T>?>(null);
        }

        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse<T>?>(null);

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
            => Task.FromResult<ApiResponse?>(null);

        public HttpResponseMessage? RawResponseToReturn { get; set; }

        public Task<HttpResponseMessage> GetRawAsync(string endpoint, CancellationToken cancellationToken = default)
        {
            LastEndpoint = endpoint;
            if (RawResponseToReturn != null)
                return Task.FromResult(RawResponseToReturn);

            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent([0x25, 0x50, 0x44, 0x46])
            });
        }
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
        Assert.Equal("Xəta baş verdi", controller.TempData["Error"]);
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

    [Fact]
    public async Task Details_Returns_View_With_BookingDetails_And_CancelPreview()
    {
        // Arrange
        var bookingDetails = new BookingDetailsViewModel
        {
            Id = 42,
            PnrCode = "AZ78KD",
            FlightNumber = "J2-101",
            DepartureAirportCode = "GYD",
            ArrivalAirportCode = "IST",
            TotalAmount = 300m,
            Status = "Confirmed",
            Tickets =
            [
                new BookingTicketItemViewModel
                {
                    TicketId = 1,
                    TicketNumber = "ET-AZ78KD-1",
                    SeatNumber = "12A",
                    PassengerFirstName = "Ali",
                    PassengerLastName = "Aliyev",
                    Price = 300m
                }
            ],
            Payment = new BookingPaymentItemViewModel
            {
                PaymentId = 1,
                Amount = 300m,
                Status = "Success"
            }
        };

        var preview = new CancelBookingPreviewViewModel
        {
            BookingId = 42,
            TotalAmount = 300m,
            RefundAmount = 240m,
            PenaltyAmount = 60m,
            RefundPercentage = 80m,
            CanCancel = true
        };

        var (controller, client) = CreateController();
        client.EndpointResponses["/api/v1/bookings/42/cancel-preview"] =
            new ApiResponse<CancelBookingPreviewViewModel>(true, "Preview", preview, 200);
        client.EndpointResponses["/api/v1/bookings/42"] =
            new ApiResponse<BookingDetailsViewModel>(true, "Success", bookingDetails, 200);

        // Act
        var result = await controller.Details(42);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BookingDetailsViewModel>(viewResult.Model);

        Assert.Equal(42, model.Id);
        Assert.Equal("AZ78KD", model.PnrCode);
        Assert.NotNull(model.CancelPreview);
        Assert.Equal(240m, model.CancelPreview.RefundAmount);
        Assert.Equal(80m, model.CancelPreview.RefundPercentage);
    }

    [Fact]
    public async Task Details_Redirects_To_Index_When_Booking_Not_Found()
    {
        // Arrange
        var apiResponse = new ApiResponse<BookingDetailsViewModel>(
            success: false,
            message: "Rezervasiya tapılmadı",
            data: null,
            statusCode: 404);

        var (controller, _) = CreateController(apiResponse);

        // Act
        var result = await controller.Details(999);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BookingsController.Index), redirect.ActionName);
        Assert.Equal("Rezervasiya tapılmadı", controller.TempData["Error"]);
    }

    [Fact]
    public async Task Cancel_Redirects_To_Details_With_Success_Message()
    {
        // Arrange
        var (controller, client) = CreateController();
        client.PostResponseToReturn = new ApiResponse<BookingDetailsViewModel>(
            success: true,
            message: "Cancelled",
            data: new BookingDetailsViewModel
            {
                Id = 42,
                PnrCode = "AZ78KD",
                Status = "Cancelled",
                RefundAmount = 240m
            },
            statusCode: 200);

        // Act
        var result = await controller.Cancel(42);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BookingsController.Details), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues?["id"]);
        Assert.NotNull(controller.TempData["Success"]);
        Assert.Contains("AZ78KD", controller.TempData["Success"]?.ToString());
        Assert.Contains("240.00", controller.TempData["Success"]?.ToString());
    }

    [Fact]
    public async Task Cancel_Redirects_To_Details_With_ErrorMessage_When_Api_Fails()
    {
        // Arrange
        var (controller, client) = CreateController();
        client.PostResponseToReturn = new ApiResponse<BookingDetailsViewModel>(
            success: false,
            message: "Uçuşa 1 saatdan az qalıb, ləğv edilə bilməz.",
            data: null,
            statusCode: 400);

        // Act
        var result = await controller.Cancel(42);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BookingsController.Details), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues?["id"]);
        Assert.Equal("Uçuşa 1 saatdan az qalıb, ləğv edilə bilməz.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task BoardingPass_Returns_File_When_Api_Succeeds()
    {
        // Arrange
        var (controller, client) = CreateController();
        var responseMsg = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent("%PDF-1.4 sample content"u8.ToArray())
        };
        responseMsg.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        responseMsg.Content.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment")
        {
            FileName = "BoardingPass_AZ78KD_12A.pdf"
        };
        client.RawResponseToReturn = responseMsg;

        // Act
        var result = await controller.BoardingPass(42, 101);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("BoardingPass_AZ78KD_12A.pdf", fileResult.FileDownloadName);
        Assert.NotEmpty(fileResult.FileContents);
        Assert.Contains("/api/v1/bookings/42/boarding-pass?ticketId=101", client.LastEndpoint);
    }

    [Fact]
    public async Task BoardingPass_Redirects_To_Details_When_Api_Fails()
    {
        // Arrange
        var (controller, client) = CreateController();
        client.RawResponseToReturn = new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest);

        // Act
        var result = await controller.BoardingPass(42, null);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BookingsController.Details), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues?["id"]);
        Assert.NotNull(controller.TempData["Error"]);
    }

    [Fact]
    public async Task Index_Calculates_Kpi_Card_Metrics()
    {
        // Arrange
        var pagedBookings = new PagedBookingsViewModel
        {
            Items =
            [
                new AdminBookingItemViewModel
                {
                    Id = 1,
                    PnrCode = "PNR01",
                    Status = "Confirmed",
                    TotalAmount = 300m
                },
                new AdminBookingItemViewModel
                {
                    Id = 2,
                    PnrCode = "PNR02",
                    Status = "Cancelled",
                    TotalAmount = 150m,
                    RefundAmount = 90m
                }
            ],
            TotalCount = 2,
            Page = 1,
            PageSize = 10
        };

        var apiResponse = new ApiResponse<PagedBookingsViewModel>(true, "Success", pagedBookings, 200);
        var (controller, _) = CreateController(apiResponse);

        // Act
        var result = await controller.Index(null, null, null, null, 1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BookingsIndexViewModel>(viewResult.Model);

        Assert.Equal(2, model.TotalCount);
        Assert.Equal(1, model.ConfirmedCount);
        Assert.Equal(1, model.CancelledCount);
        Assert.Equal(300m, model.TotalRevenue);
    }

    [Fact]
    public async Task ExportCsv_Returns_FileContentResult_With_Csv_Data()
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
                    AirlineName = "AZAL",
                    DepartureAirportCode = "GYD",
                    ArrivalAirportCode = "IST",
                    DepartureTimeUtc = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                    PassengerCount = 1,
                    PassengerNames = "Ali Aliyev",
                    ContactEmail = "ali@example.com",
                    ContactPhone = "+994501234567",
                    TotalAmount = 250.50m,
                    RefundAmount = null,
                    Status = "Confirmed",
                    CreatedAtUtc = new DateTime(2026, 11, 20, 15, 30, 0, DateTimeKind.Utc)
                }
            ],
            TotalCount = 1,
            Page = 1,
            PageSize = 100
        };

        var apiResponse = new ApiResponse<PagedBookingsViewModel>(true, "Success", pagedBookings, 200);
        var (controller, client) = CreateController(apiResponse);

        // Act
        var result = await controller.ExportCsv("AZ78KD", "Confirmed", null, null);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv", fileResult.ContentType);
        Assert.StartsWith("Rezervasiyalar_", fileResult.FileDownloadName);
        Assert.EndsWith(".csv", fileResult.FileDownloadName);

        var csvContent = System.Text.Encoding.UTF8.GetString(fileResult.FileContents);
        Assert.Contains("PNR,Reys,Hava Yolu", csvContent);
        Assert.Contains("\"AZ78KD\"", csvContent);
        Assert.Contains("\"J2-101\"", csvContent);
        Assert.Contains("250.50", csvContent);
        Assert.Contains("/api/v1/bookings?pageNumber=1&pageSize=100&search=AZ78KD&status=Confirmed", client.LastEndpoint);
    }

    [Fact]
    public async Task ExportCsv_Paginates_In_100_Item_Batches_And_Neutralizes_Formula_Injection()
    {
        // Arrange
        var page1Items = Enumerable.Range(1, 100)
            .Select(i => new AdminBookingItemViewModel
            {
                Id = i,
                PnrCode = $"PNR{i:D3}",
                FlightNumber = "J2-101",
                DepartureAirportCode = "GYD",
                ArrivalAirportCode = "IST",
                PassengerNames = i == 1 ? "=CMD|' /C calc'!A0" : $"Passenger {i}",
                Status = "Confirmed",
                TotalAmount = 100m,
                DepartureTimeUtc = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                CreatedAtUtc = new DateTime(2026, 11, 20, 15, 30, 0, DateTimeKind.Utc)
            })
            .ToList();

        var page2Items = new List<AdminBookingItemViewModel>
        {
            new()
            {
                Id = 101,
                PnrCode = "PNR101",
                FlightNumber = "J2-102",
                DepartureAirportCode = "GYD",
                ArrivalAirportCode = "DXB",
                PassengerNames = "Final Passenger",
                Status = "Confirmed",
                TotalAmount = 200m,
                DepartureTimeUtc = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc),
                CreatedAtUtc = new DateTime(2026, 11, 21, 15, 30, 0, DateTimeKind.Utc)
            }
        };

        var (controller, client) = CreateController();
        client.EndpointResponses["pageNumber=1&pageSize=100"] = new ApiResponse<PagedBookingsViewModel>(
            true,
            "Success",
            new PagedBookingsViewModel { Items = page1Items, TotalCount = 101, Page = 1, PageSize = 100 },
            200);
        client.EndpointResponses["pageNumber=2&pageSize=100"] = new ApiResponse<PagedBookingsViewModel>(
            true,
            "Success",
            new PagedBookingsViewModel { Items = page2Items, TotalCount = 101, Page = 2, PageSize = 100 },
            200);

        // Act
        var result = await controller.ExportCsv(null, null, null, null);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(result);
        var csvContent = System.Text.Encoding.UTF8.GetString(fileResult.FileContents);
        Assert.Contains("\"PNR001\"", csvContent);
        Assert.Contains("\"PNR101\"", csvContent);
        Assert.Contains("\"'=CMD|' /C calc'!A0\"", csvContent);
        Assert.Contains("pageNumber=2&pageSize=100", client.LastEndpoint);
    }
}
