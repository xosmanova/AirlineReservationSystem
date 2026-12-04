using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class FlightsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<FlightsController> _logger;
    private const int PageSize = 10;

    public FlightsController(IApiClient apiClient, ILogger<FlightsController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private async Task<List<AirlineItemViewModel>> GetAirlinesAsync()
    {
        var response = await _apiClient.GetAsync<List<AirlineItemViewModel>>("/api/v1/airlines");
        this.ShowApiError(response, "Aviaşirkətləri yükləmək mümkün olmadı.");
        return response?.Data ?? [];
    }

    private async Task<List<AircraftItemViewModel>> GetAircraftsAsync()
    {
        var response = await _apiClient.GetAsync<List<AircraftItemViewModel>>("/api/v1/aircrafts");
        this.ShowApiError(response, "Təyyarələri yükləmək mümkün olmadı.");
        return response?.Data ?? [];
    }

    private async Task<List<AirportItemViewModel>> GetAirportsAsync()
    {
        var response = await _apiClient.GetAsync<List<AirportItemViewModel>>("/api/v1/airports/all");
        this.ShowApiError(response, "Hava limanlarını yükləmək mümkün olmadı.");
        return response?.Data ?? [];
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? origin,
        string? destination,
        FlightStatus? status,
        int page = 1)
    {
        var flightsResponse = await _apiClient.GetAsync<List<FlightItemViewModel>>("/api/v1/flights/all");
        this.ShowApiError(flightsResponse, "Uçuşları yükləmək mümkün olmadı.");
        var allFlights = flightsResponse?.Data ?? [];
        var airports = await GetAirportsAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            allFlights = allFlights.Where(f =>
                f.FlightNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.AirlineName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.DepartureCity.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.ArrivalCity.Contains(term, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        if (!string.IsNullOrWhiteSpace(origin))
        {
            allFlights = allFlights.Where(f => f.DepartureAirportIata.Equals(origin.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(destination))
        {
            allFlights = allFlights.Where(f => f.ArrivalAirportIata.Equals(destination.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (status.HasValue)
        {
            allFlights = allFlights.Where(f => f.Status == status.Value).ToList();
        }

        allFlights = FlightSortingHelper.SortUpcomingFirst(allFlights);

        var totalItems = allFlights.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var pagedFlights = allFlights
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search)) routeParams["search"] = search;
        if (!string.IsNullOrWhiteSpace(origin)) routeParams["origin"] = origin;
        if (!string.IsNullOrWhiteSpace(destination)) routeParams["destination"] = destination;
        if (status.HasValue) routeParams["status"] = status.Value.ToString();

        var viewModel = new FlightsIndexViewModel
        {
            Flights = pagedFlights,
            AvailableAirports = airports,
            Search = search,
            Origin = origin,
            Destination = destination,
            Status = status,
            Pagination = new PaginationModel
            {
                CurrentPage = currentPage,
                TotalPages = totalPages,
                PageSize = PageSize,
                TotalItems = totalItems,
                Action = nameof(Index),
                Controller = "Flights",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? departureAirportId = null, int? arrivalAirportId = null)
    {
        var viewModel = new CreateFlightViewModel
        {
            DepartureAirportId = departureAirportId ?? 0,
            ArrivalAirportId = arrivalAirportId ?? 0,
            AvailableAirlines = await GetAirlinesAsync(),
            AvailableAircrafts = await GetAircraftsAsync(),
            AvailableAirports = await GetAirportsAsync()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFlightViewModel viewModel)
    {
        if (viewModel.DepartureAirportId == viewModel.ArrivalAirportId)
        {
            ModelState.AddModelError(nameof(viewModel.ArrivalAirportId), "Qalxış və eniş hava limanları eyni ola bilməz.");
        }

        if (viewModel.ArrivalTime <= viewModel.DepartureTime)
        {
            ModelState.AddModelError(nameof(viewModel.ArrivalTime), "Eniş vaxtı qalxış vaxtından sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            viewModel.AvailableAircrafts = await GetAircraftsAsync();
            viewModel.AvailableAirports = await GetAirportsAsync();
            return View(viewModel);
        }

        var payload = new
        {
            flightNumber = viewModel.FlightNumber.Trim().ToUpperInvariant(),
            airlineId = viewModel.AirlineId,
            aircraftId = viewModel.AircraftId,
            departureAirportId = viewModel.DepartureAirportId,
            arrivalAirportId = viewModel.ArrivalAirportId,
            departureTimeUtc = viewModel.DepartureTime,
            arrivalTimeUtc = viewModel.ArrivalTime,
            basePrice = viewModel.BasePrice,
            stops = viewModel.Stops
        };

        var response = await _apiClient.PostAsync<FlightItemViewModel>("/api/v1/flights", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Reys yaradılarkən xəta baş verdi.");
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            viewModel.AvailableAircrafts = await GetAircraftsAsync();
            viewModel.AvailableAirports = await GetAirportsAsync();
            return View(viewModel);
        }

        TempData["Success"] = $"'{viewModel.FlightNumber}' reysi uğurla yaradıldı və cədvələ əlavə edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> BulkCreate(int? departureAirportId = null, int? arrivalAirportId = null)
    {
        var viewModel = new BulkCreateFlightsViewModel
        {
            DepartureAirportId = departureAirportId ?? 0,
            ArrivalAirportId = arrivalAirportId ?? 0,
            AvailableAirlines = await GetAirlinesAsync(),
            AvailableAircrafts = await GetAircraftsAsync(),
            AvailableAirports = await GetAirportsAsync()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkCreate(BulkCreateFlightsViewModel viewModel)
    {
        if (viewModel.DepartureAirportId == viewModel.ArrivalAirportId)
        {
            ModelState.AddModelError(nameof(viewModel.ArrivalAirportId), "Qalxış və eniş hava limanları eyni ola bilməz.");
        }

        if (viewModel.StartDate > viewModel.EndDate)
        {
            ModelState.AddModelError(nameof(viewModel.EndDate), "Bitmə tarixi başlanğıc tarixindən tez ola bilməz.");
        }

        if (!ModelState.IsValid)
        {
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            viewModel.AvailableAircrafts = await GetAircraftsAsync();
            viewModel.AvailableAirports = await GetAirportsAsync();
            return View(viewModel);
        }

        var payload = new
        {
            flightNumber = viewModel.FlightNumber.Trim().ToUpperInvariant(),
            airlineId = viewModel.AirlineId,
            aircraftId = viewModel.AircraftId,
            departureAirportId = viewModel.DepartureAirportId,
            arrivalAirportId = viewModel.ArrivalAirportId,
            departureTimeOfDay = viewModel.DepartureTimeOfDay,
            durationMinutes = viewModel.DurationMinutes,
            startDate = viewModel.StartDate.ToString("yyyy-MM-dd"),
            endDate = viewModel.EndDate.ToString("yyyy-MM-dd"),
            daysOfWeek = viewModel.DaysOfWeek,
            basePrice = viewModel.BasePrice,
            stops = viewModel.Stops
        };

        var response = await _apiClient.PostAsync<BulkCreateFlightsResultViewModel>("/api/v1/flights/bulk", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Kütləvi reys cədvəli yaradılarkən xəta baş verdi.");
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            viewModel.AvailableAircrafts = await GetAircraftsAsync();
            viewModel.AvailableAirports = await GetAirportsAsync();
            return View(viewModel);
        }

        TempData["Success"] = response.Message ?? $"Cədvələ {response.Data?.CreatedFlightsCount ?? 0} yeni reys toqquşmasız əlavə edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _apiClient.GetAsync<FlightItemViewModel>($"/api/v1/flights/{id}");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = "Uçuş tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var aircrafts = await GetAircraftsAsync();

        var viewModel = new EditFlightViewModel
        {
            Id = response.Data.Id,
            FlightNumber = response.Data.FlightNumber,
            AirlineName = response.Data.AirlineName,
            DepartureCity = response.Data.DepartureCity,
            ArrivalCity = response.Data.ArrivalCity,
            AircraftId = response.Data.AircraftId,
            DepartureTime = response.Data.DepartureTimeUtc,
            ArrivalTime = response.Data.ArrivalTimeUtc,
            BasePrice = response.Data.BasePrice,
            Status = response.Data.Status,
            AllowedNextStatuses = response.Data.AllowedNextStatuses,
            CanEditDetails = response.Data.CanEditDetails,
            AvailableAircrafts = aircrafts
        };

        return View(viewModel);
    }

    /// <summary>
    /// Refills what the posted form does not carry (aircraft list, current status and the API's
    /// allowed transitions) before the edit view is shown again after an error.
    /// </summary>
    private async Task PrepareEditFormAsync(EditFlightViewModel viewModel)
    {
        viewModel.AvailableAircrafts = await GetAircraftsAsync();

        var current = await _apiClient.GetAsync<FlightItemViewModel>($"/api/v1/flights/{viewModel.Id}");
        if (current is { Success: true, Data: not null })
        {
            viewModel.Status = current.Data.Status;
            viewModel.AllowedNextStatuses = current.Data.AllowedNextStatuses;
            viewModel.CanEditDetails = current.Data.CanEditDetails;
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditFlightViewModel viewModel)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (viewModel.ArrivalTime <= viewModel.DepartureTime)
        {
            ModelState.AddModelError(nameof(viewModel.ArrivalTime), "Eniş vaxtı qalxış vaxtından sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            await PrepareEditFormAsync(viewModel);
            return View(viewModel);
        }

        var payload = new
        {
            aircraftId = viewModel.AircraftId,
            departureTimeUtc = viewModel.DepartureTime,
            arrivalTimeUtc = viewModel.ArrivalTime,
            basePrice = viewModel.BasePrice
        };

        var response = await _apiClient.PutAsync<FlightItemViewModel>($"/api/v1/flights/{id}", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Uçuş məlumatları yenilənərkən xəta baş verdi.");
            await PrepareEditFormAsync(viewModel);
            return View(viewModel);
        }

        TempData["Success"] = $"'{viewModel.FlightNumber}' məlumatları uğurla yeniləndi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, FlightStatus status)
    {
        var payload = new { status };
        var response = await _apiClient.PostAsync<FlightItemViewModel>($"/api/v1/flights/{id}/status", payload);

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Status dəyişdirilərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = $"Uçuş statusu '{status}' olaraq yeniləndi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var response = await _apiClient.PostAsync<FlightCancellationResultViewModel>($"/api/v1/flights/{id}/cancel", null);

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Reys ləğv edilərkən xəta baş verdi.";
        }
        else if (response.Data is { RefundFailedCount: > 0 })
        {
            // Some refunds did not go through: shown as a warning, never as a plain success
            TempData["Warning"] = response.Message
                ?? $"Reys ləğv edildi, amma {response.Data.RefundFailedCount} rezervasiyanın ödənişi geri qaytarıla bilmədi.";
        }
        else
        {
            TempData["Success"] = response.Message ?? "Reys uğurla ləğv edildi və bütün biletlər 100% geri qaytarıldı.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Seats(int id)
    {
        return RedirectToAction("Flight", "SeatInventory", new { id });
    }
}
