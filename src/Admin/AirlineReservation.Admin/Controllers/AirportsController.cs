using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class AirportsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<AirportsController> _logger;
    private const int PageSize = 10;

    public AirportsController(IApiClient apiClient, ILogger<AirportsController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var response = await _apiClient.GetAsync<List<AirportItemViewModel>>("/api/v1/airports/all");
        this.ShowApiError(response, "Hava limanlarını yükləmək mümkün olmadı.");
        var allAirports = response?.Data ?? [];

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            allAirports = allAirports.Where(a =>
                a.IataCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.City.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Country.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(a.Aliases) && a.Aliases.Contains(term, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        var totalItems = allAirports.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var pagedAirports = allAirports
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }

        var viewModel = new AirportsIndexViewModel
        {
            Airports = pagedAirports,
            Search = search,
            Pagination = new PaginationModel
            {
                CurrentPage = currentPage,
                TotalPages = totalPages,
                PageSize = PageSize,
                TotalItems = totalItems,
                Action = nameof(Index),
                Controller = "Airports",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateAirportViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAirportViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.IataCode = model.IataCode.Trim().ToUpperInvariant();
        model.Name = model.Name.Trim();
        model.City = model.City.Trim();
        model.Country = model.Country.Trim();
        model.TimeZone = model.TimeZone.Trim();
        model.Aliases = string.IsNullOrWhiteSpace(model.Aliases) ? null : model.Aliases.Trim();

        var response = await _apiClient.PostAsync<AirportItemViewModel>("/api/v1/airports", model);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Hava limanı əlavə edilərkən xəta baş verdi.");
            return View(model);
        }

        TempData["Success"] = $"'{model.Name}' ({model.IataCode}) hava limanı uğurla əlavə edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _apiClient.GetAsync<AirportItemViewModel>($"/api/v1/airports/{id}");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = "Hava limanı tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new EditAirportViewModel
        {
            Id = response.Data.Id,
            IataCode = response.Data.IataCode,
            Name = response.Data.Name,
            City = response.Data.City,
            Country = response.Data.Country,
            TimeZone = response.Data.Timezone,
            Aliases = response.Data.Aliases
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditAirportViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var payload = new
        {
            name = model.Name.Trim(),
            city = model.City.Trim(),
            country = model.Country.Trim(),
            timeZone = model.TimeZone.Trim(),
            aliases = string.IsNullOrWhiteSpace(model.Aliases) ? null : model.Aliases.Trim()
        };

        var response = await _apiClient.PutAsync<AirportItemViewModel>($"/api/v1/airports/{id}", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Hava limanı yenilənərkən xəta baş verdi.");
            return View(model);
        }

        TempData["Success"] = $"'{model.Name}' məlumatları uğurla yeniləndi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/airports/{id}");

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Hava limanı silinərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = "Hava limanı uğurla silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
