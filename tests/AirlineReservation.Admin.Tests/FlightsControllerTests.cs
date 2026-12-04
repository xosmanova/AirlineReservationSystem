using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Helpers;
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

        public object? LastPutPayload { get; private set; }

        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
        {
            LastPutPayload = data;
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
    public async Task Edit_Post_NeverSendsStatus_ToApi()
    {
        // Arrange: the form still carries the (read-only) status, but it must not reach PUT /flights/{id}
        var fakeClient = new FakeApiClient
        {
            PutResponse = new ApiResponse<FlightItemViewModel>(true, "Updated", new FlightItemViewModel { Id = 5 }, 200)
        };
        var controller = CreateController(fakeClient, out _);
        var viewModel = new EditFlightViewModel
        {
            Id = 5,
            FlightNumber = "J2-075",
            AircraftId = 2,
            DepartureTime = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc),
            ArrivalTime = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc),
            BasePrice = 199m,
            Status = FlightStatus.Cancelled
        };

        // Act
        var result = await controller.Edit(5, viewModel);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        var json = JsonSerializer.Serialize(fakeClient.LastPutPayload);
        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.TryGetProperty("status", out _), $"PUT payload must not contain status: {json}");
        Assert.True(document.RootElement.TryGetProperty("basePrice", out _));
    }

    [Fact]
    public async Task Edit_Get_TakesAllowedStatusesAndEditability_FromApi()
    {
        var flight = new FlightItemViewModel
        {
            Id = 5,
            FlightNumber = "J2-075",
            Status = FlightStatus.Boarding,
            AllowedNextStatuses = [FlightStatus.Delayed, FlightStatus.Departed, FlightStatus.Cancelled],
            CanEditDetails = false
        };
        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<FlightItemViewModel>(true, "OK", flight, 200)
        };
        var controller = CreateController(fakeClient, out _);

        var result = await controller.Edit(5) as ViewResult;

        var model = Assert.IsType<EditFlightViewModel>(result!.Model);
        Assert.False(model.CanEditDetails);
        Assert.True(model.CanCancel);
        // Cancellation is offered only through the cancel button (with refunds), never in the dropdown
        Assert.Equal([FlightStatus.Delayed, FlightStatus.Departed], model.SelectableNextStatuses);
    }

    [Fact]
    public async Task Edit_Post_OnApiError_ReloadsCurrentStatusRules_FromApi()
    {
        // The flight departed while the form was open: the API refuses the PUT
        var departed = new FlightItemViewModel
        {
            Id = 5,
            Status = FlightStatus.Departed,
            AllowedNextStatuses = [FlightStatus.Landed],
            CanEditDetails = false
        };
        var fakeClient = new FakeApiClient
        {
            GetResponse = new ApiResponse<FlightItemViewModel>(true, "OK", departed, 200),
            PutResponse = new ApiResponse<FlightItemViewModel>(false, "yalnız Scheduled və ya Delayed", null, 409)
        };
        var controller = CreateController(fakeClient, out _);
        var posted = new EditFlightViewModel
        {
            Id = 5,
            FlightNumber = "J2-075",
            AircraftId = 1,
            DepartureTime = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc),
            ArrivalTime = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc),
            BasePrice = 100m,
            Status = FlightStatus.Scheduled,
            CanEditDetails = true
        };

        var result = await controller.Edit(5, posted) as ViewResult;

        var model = Assert.IsType<EditFlightViewModel>(result!.Model);
        Assert.Equal(FlightStatus.Departed, model.Status);
        Assert.False(model.CanEditDetails);
        Assert.False(model.CanCancel);
        Assert.Equal([FlightStatus.Landed], model.SelectableNextStatuses);
    }

    [Theory]
    [InlineData(FlightStatus.Departed, false)]
    [InlineData(FlightStatus.Landed, false)]
    [InlineData(FlightStatus.Boarding, true)]
    public void FlightItem_CanCancel_FollowsApiAllowedStatuses(FlightStatus status, bool expected)
    {
        var allowed = new Dictionary<FlightStatus, List<FlightStatus>>
        {
            [FlightStatus.Departed] = [FlightStatus.Landed],
            [FlightStatus.Landed] = [],
            [FlightStatus.Boarding] = [FlightStatus.Delayed, FlightStatus.Departed, FlightStatus.Cancelled]
        };

        var item = new FlightItemViewModel { Status = status, AllowedNextStatuses = allowed[status] };

        Assert.Equal(expected, item.CanCancel);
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
    public async Task Cancel_Post_WithFailedRefunds_ShowsWarning_NotSuccess()
    {
        var resultDto = new FlightCancellationResultViewModel
        {
            FlightId = 10,
            FlightNumber = "J2-075",
            CancelledBookingsCount = 3,
            TotalRefundedAmount = 500m,
            RefundFailedCount = 1
        };
        var fakeClient = new FakeApiClient
        {
            PostResponse = new ApiResponse<FlightCancellationResultViewModel>(true, "DİQQƏT: 1 rezervasiyanın ödənişi geri qaytarıla bilmədi.", resultDto, 200)
        };

        var controller = CreateController(fakeClient, out var tempData);

        var result = await controller.Cancel(10) as RedirectToActionResult;

        Assert.NotNull(result);
        Assert.False(tempData.ContainsKey("Success"));
        Assert.Contains("geri qaytarıla bilmədi", tempData["Warning"]!.ToString());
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

    [Fact]
    public void FlightItemViewModel_DeserializesNestedApiFlightDtoJson_PopulatesFlatProperties()
    {
        const string json = """
        {
          "id": 42,
          "flightNumber": "TK-339",
          "airlineId": 2,
          "airline": {
            "id": 2,
            "code": "TK",
            "name": "Turkish Airlines",
            "logoUrl": "https://cdn.example/tk.png"
          },
          "aircraftId": 5,
          "aircraftModel": "Airbus A321",
          "totalSeats": 180,
          "availableSeatsCount": 140,
          "departureAirportId": 1,
          "departureAirport": {
            "id": 1,
            "iataCode": "GYD",
            "name": "Heydar Aliyev International Airport",
            "city": "Baku",
            "country": "Azerbaijan",
            "timezone": "Asia/Baku"
          },
          "arrivalAirportId": 2,
          "arrivalAirport": {
            "id": 2,
            "iataCode": "IST",
            "name": "Istanbul Airport",
            "city": "Istanbul",
            "country": "Turkey",
            "timezone": "Europe/Istanbul"
          },
          "departureTimeUtc": "2026-12-10T08:30:00Z",
          "arrivalTimeUtc": "2026-12-10T11:30:00Z",
          "stops": 0,
          "basePrice": 215.50,
          "status": "Scheduled"
        }
        """;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        var vm = JsonSerializer.Deserialize<FlightItemViewModel>(json, options);

        Assert.NotNull(vm);
        Assert.Equal(42, vm.Id);
        Assert.Equal("TK-339", vm.FlightNumber);
        Assert.Equal("Turkish Airlines", vm.AirlineName);
        Assert.Equal("TK", vm.AirlineCode);
        Assert.Equal("GYD", vm.DepartureAirportIata);
        Assert.Equal("Baku", vm.DepartureCity);
        Assert.Equal("IST", vm.ArrivalAirportIata);
        Assert.Equal("Istanbul", vm.ArrivalCity);
        Assert.Equal(FlightStatus.Scheduled, vm.Status);
    }

    [Fact]
    public async Task Index_SearchMatchesNestedAirlineNameAndCities()
    {
        var flights = new List<FlightItemViewModel>
        {
            new()
            {
                Id = 1,
                FlightNumber = "J2-101",
                Airline = new AirlineItemViewModel { Id = 1, Code = "J2", Name = "Azerbaijan Airlines" },
                DepartureAirport = new AirportItemViewModel { Id = 1, IataCode = "GYD", City = "Baku" },
                ArrivalAirport = new AirportItemViewModel { Id = 2, IataCode = "IST", City = "Istanbul" },
                DepartureTimeUtc = DateTime.UtcNow.AddDays(2)
            },
            new()
            {
                Id = 2,
                FlightNumber = "LH-612",
                Airline = new AirlineItemViewModel { Id = 3, Code = "LH", Name = "Lufthansa" },
                DepartureAirport = new AirportItemViewModel { Id = 1, IataCode = "GYD", City = "Baku" },
                ArrivalAirport = new AirportItemViewModel { Id = 4, IataCode = "FRA", City = "Frankfurt" },
                DepartureTimeUtc = DateTime.UtcNow.AddDays(3)
            }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<List<FlightItemViewModel>>(true, "OK", flights, 200),
                new ApiResponse<List<AirportItemViewModel>>(true, "OK", [], 200))
        };

        var controller = CreateController(fakeClient, out _);

        var byAirline = await controller.Index("Lufthansa", null, null, null, 1) as ViewResult;
        var byAirlineModel = Assert.IsType<FlightsIndexViewModel>(byAirline!.Model);
        Assert.Single(byAirlineModel.Flights);
        Assert.Equal("LH-612", byAirlineModel.Flights[0].FlightNumber);

        var byCity = await controller.Index("Istanbul", null, null, null, 1) as ViewResult;
        var byCityModel = Assert.IsType<FlightsIndexViewModel>(byCity!.Model);
        Assert.Single(byCityModel.Flights);
        Assert.Equal("J2-101", byCityModel.Flights[0].FlightNumber);
    }

    [Fact]
    public async Task Index_OriginAndDestinationFiltersMatchNestedAirports()
    {
        var flights = new List<FlightItemViewModel>
        {
            new()
            {
                Id = 1,
                FlightNumber = "J2-101",
                DepartureAirport = new AirportItemViewModel { Id = 1, IataCode = "GYD", City = "Baku" },
                ArrivalAirport = new AirportItemViewModel { Id = 2, IataCode = "IST", City = "Istanbul" },
                DepartureTimeUtc = DateTime.UtcNow.AddDays(2)
            },
            new()
            {
                Id = 2,
                FlightNumber = "J2-205",
                DepartureAirport = new AirportItemViewModel { Id = 1, IataCode = "GYD", City = "Baku" },
                ArrivalAirport = new AirportItemViewModel { Id = 3, IataCode = "DXB", City = "Dubai" },
                DepartureTimeUtc = DateTime.UtcNow.AddDays(1)
            }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<List<FlightItemViewModel>>(true, "OK", flights, 200),
                new ApiResponse<List<AirportItemViewModel>>(true, "OK", [], 200))
        };

        var controller = CreateController(fakeClient, out _);

        var result = await controller.Index(null, "GYD", "DXB", null, 1) as ViewResult;
        var model = Assert.IsType<FlightsIndexViewModel>(result!.Model);
        Assert.Single(model.Flights);
        Assert.Equal("J2-205", model.Flights[0].FlightNumber);
    }

    [Fact]
    public async Task Index_SortsUpcomingFlightsSoonestFirst_AndPastFlightsLast()
    {
        var flights = new List<FlightItemViewModel>
        {
            new() { Id = 1, FlightNumber = "PAST-OLD", DepartureTimeUtc = DateTime.UtcNow.AddDays(-5) },
            new() { Id = 2, FlightNumber = "FUT-FAR", DepartureTimeUtc = DateTime.UtcNow.AddDays(10) },
            new() { Id = 3, FlightNumber = "PAST-RECENT", DepartureTimeUtc = DateTime.UtcNow.AddHours(-2) },
            new() { Id = 4, FlightNumber = "FUT-SOON", DepartureTimeUtc = DateTime.UtcNow.AddHours(3) }
        };

        var fakeClient = new FakeApiClient
        {
            GetResponse = Tuple.Create<object, object>(
                new ApiResponse<List<FlightItemViewModel>>(true, "OK", flights, 200),
                new ApiResponse<List<AirportItemViewModel>>(true, "OK", [], 200))
        };

        var controller = CreateController(fakeClient, out _);

        var result = await controller.Index(null, null, null, null, 1) as ViewResult;
        var model = Assert.IsType<FlightsIndexViewModel>(result!.Model);

        Assert.Equal(
            ["FUT-SOON", "FUT-FAR", "PAST-RECENT", "PAST-OLD"],
            model.Flights.Select(f => f.FlightNumber).ToArray());
    }
}
