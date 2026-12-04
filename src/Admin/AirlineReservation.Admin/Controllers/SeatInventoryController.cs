using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Models.Seats;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class SeatInventoryController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<SeatInventoryController> _logger;
    private const int PageSize = 10;

    public SeatInventoryController(IApiClient apiClient, ILogger<SeatInventoryController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var flightsResponse = await _apiClient.GetAsync<List<FlightItemViewModel>>("/api/v1/flights/all");
        this.ShowApiError(flightsResponse, "Uçuşları yükləmək mümkün olmadı.");
        var allFlights = flightsResponse?.Data ?? [];

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            allFlights = allFlights.Where(f =>
                f.FlightNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.DepartureCity.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.ArrivalCity.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.AirlineName.Contains(term, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        var totalItems = allFlights.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var pagedFlights = FlightSortingHelper.SortUpcomingFirst(allFlights)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }

        var viewModel = new FlightsIndexViewModel
        {
            Flights = pagedFlights,
            Search = search,
            Pagination = new PaginationModel
            {
                CurrentPage = currentPage,
                TotalPages = totalPages,
                PageSize = PageSize,
                TotalItems = totalItems,
                Action = nameof(Index),
                Controller = "SeatInventory",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Flight(int id)
    {
        var response = await _apiClient.GetAsync<FlightSeatInventoryViewModel>($"/api/v1/flights/{id}/inventory");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = response?.Message ?? "Reys oturacaq inventarı tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var inventory = response.Data;

        try
        {
            var cateringResponse = await _apiClient.GetAsync<FlightCateringReportViewModel>($"/api/v1/flights/{id}/catering");
            if (cateringResponse is { Success: true, Data: not null })
            {
                inventory.CateringReport = cateringResponse.Data;
            }
            else
            {
                inventory.CateringLoadFailed = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load catering report for flight {FlightId}", id);
            inventory.CateringLoadFailed = true;
        }

        return View(inventory);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BlockSeat(BlockSeatViewModel model)
    {
        var payload = new { reason = model.Reason };
        var response = await _apiClient.PostAsync<int>($"/api/v1/flights/{model.FlightId}/seats/{model.SeatId}/block", payload);

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Oturacaq bloklanarkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = response.Message ?? "Oturacaq uğurla bloklandı.";
        }

        return RedirectToAction(nameof(Flight), new { id = model.FlightId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnblockSeat(int flightId, int seatId)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/flights/{flightId}/seats/{seatId}/block");

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Oturacaq blokdan çıxarılarkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = response.Message ?? "Oturacaq blokdan çıxarıldı.";
        }

        return RedirectToAction(nameof(Flight), new { id = flightId });
    }
}
