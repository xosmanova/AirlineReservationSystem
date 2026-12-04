using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class AircraftsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<AircraftsController> _logger;
    private const int PageSize = 10;

    public AircraftsController(IApiClient apiClient, ILogger<AircraftsController> logger)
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

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? airlineId, int page = 1)
    {
        var aircraftResponse = await _apiClient.GetAsync<List<AircraftItemViewModel>>("/api/v1/aircrafts");
        this.ShowApiError(aircraftResponse, "Təyyarələri yükləmək mümkün olmadı.");
        var allAircrafts = aircraftResponse?.Data ?? [];
        var airlines = await GetAirlinesAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            allAircrafts = allAircrafts.Where(a =>
                a.Model.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.TailNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.AirlineName.Contains(term, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        if (airlineId.HasValue && airlineId.Value > 0)
        {
            allAircrafts = allAircrafts.Where(a => a.AirlineId == airlineId.Value).ToList();
        }

        var totalItems = allAircrafts.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var pagedAircrafts = allAircrafts
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }
        if (airlineId.HasValue && airlineId.Value > 0)
        {
            routeParams["airlineId"] = airlineId.Value.ToString();
        }

        var viewModel = new AircraftsIndexViewModel
        {
            Aircrafts = pagedAircrafts,
            AvailableAirlines = airlines,
            Search = search,
            AirlineId = airlineId,
            Pagination = new PaginationModel
            {
                CurrentPage = currentPage,
                TotalPages = totalPages,
                PageSize = PageSize,
                TotalItems = totalItems,
                Action = nameof(Index),
                Controller = "Aircrafts",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var airlines = await GetAirlinesAsync();
        return View(new CreateAircraftViewModel
        {
            AvailableAirlines = airlines
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAircraftViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            return View(viewModel);
        }

        viewModel.TailNumber = viewModel.TailNumber.Trim().ToUpperInvariant();
        viewModel.Model = viewModel.Model.Trim();

        var payload = new
        {
            model = viewModel.Model,
            tailNumber = viewModel.TailNumber,
            airlineId = viewModel.AirlineId,
            totalRows = viewModel.TotalRows,
            layoutType = viewModel.LayoutType
        };

        var response = await _apiClient.PostAsync<AircraftItemViewModel>("/api/v1/aircrafts", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Təyyarə əlavə edilərkən xəta baş verdi.");
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            return View(viewModel);
        }

        TempData["Success"] = $"'{viewModel.Model}' ({viewModel.TailNumber}) təyyarəsi və oturacaq planı uğurla yaradıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _apiClient.GetAsync<AircraftItemViewModel>($"/api/v1/aircrafts/{id}");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = "Təyyarə tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var airlines = await GetAirlinesAsync();

        var viewModel = new EditAircraftViewModel
        {
            Id = response.Data.Id,
            Model = response.Data.Model,
            TailNumber = response.Data.TailNumber,
            AirlineId = response.Data.AirlineId,
            TotalSeats = response.Data.TotalSeats,
            AvailableAirlines = airlines
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditAircraftViewModel viewModel)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            return View(viewModel);
        }

        var payload = new
        {
            model = viewModel.Model.Trim(),
            tailNumber = viewModel.TailNumber.Trim().ToUpperInvariant(),
            airlineId = viewModel.AirlineId
        };

        var response = await _apiClient.PutAsync<AircraftItemViewModel>($"/api/v1/aircrafts/{id}", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Təyyarə yenilənərkən xəta baş verdi.");
            viewModel.AvailableAirlines = await GetAirlinesAsync();
            return View(viewModel);
        }

        TempData["Success"] = $"'{viewModel.Model}' ({viewModel.TailNumber}) məlumatları uğurla yeniləndi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/aircrafts/{id}");

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Təyyarə silinərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = "Təyyarə uğurla silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> SeatTemplate(int id)
    {
        var response = await _apiClient.GetAsync<AircraftSeatTemplateViewModel>($"/api/v1/aircrafts/{id}/seats");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = response?.Message ?? "Təyyarə sxemi tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(response.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRowSeats(UpdateRowSeatsViewModel viewModel)
    {
        if (viewModel.FromRow <= 0 || viewModel.ToRow <= 0 || viewModel.FromRow > viewModel.ToRow)
        {
            TempData["Error"] = "Sıra aralığı düzgün daxil edilməyib.";
            return RedirectToAction(nameof(SeatTemplate), new { id = viewModel.AircraftId });
        }

        var payload = new
        {
            fromRow = viewModel.FromRow,
            toRow = viewModel.ToRow,
            seatClass = viewModel.SeatClass,
            basePriceMultiplier = viewModel.BasePriceMultiplier,
            isExitRow = viewModel.IsExitRow
        };

        var response = await _apiClient.PutAsync<bool>($"/api/v1/aircrafts/{viewModel.AircraftId}/seats/rows", payload);

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Sıra oturacaqları yenilənərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = response.Message ?? "Sıra oturacaqları uğurla yeniləndi.";
        }

        return RedirectToAction(nameof(SeatTemplate), new { id = viewModel.AircraftId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSingleSeat(UpdateSingleSeatViewModel viewModel)
    {
        var payload = new[]
        {
            new
            {
                seatId = viewModel.SeatId,
                seatClass = viewModel.SeatClass,
                basePriceMultiplier = viewModel.BasePriceMultiplier,
                isExitRow = viewModel.IsExitRow
            }
        };

        var response = await _apiClient.PutAsync<bool>($"/api/v1/aircrafts/{viewModel.AircraftId}/seats", payload);

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Oturacaq konfiqurasiyası yenilənərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = response.Message ?? "Oturacaq konfiqurasiyası uğurla yeniləndi.";
        }

        return RedirectToAction(nameof(SeatTemplate), new { id = viewModel.AircraftId });
    }
}
