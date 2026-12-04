using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class AirlinesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<AirlinesController> _logger;
    private const int PageSize = 10;

    public AirlinesController(IApiClient apiClient, ILogger<AirlinesController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var response = await _apiClient.GetAsync<List<AirlineItemViewModel>>("/api/v1/airlines");
        this.ShowApiError(response, "Aviaşirkətləri yükləmək mümkün olmadı.");
        var allAirlines = response?.Data ?? [];

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            allAirlines = allAirlines.Where(a =>
                a.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        var totalItems = allAirlines.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        var pagedAirlines = allAirlines
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }

        var viewModel = new AirlinesIndexViewModel
        {
            Airlines = pagedAirlines,
            Search = search,
            Pagination = new PaginationModel
            {
                CurrentPage = currentPage,
                TotalPages = totalPages,
                PageSize = PageSize,
                TotalItems = totalItems,
                Action = nameof(Index),
                Controller = "Airlines",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateAirlineViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAirlineViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Code = model.Code.Trim().ToUpperInvariant();
        model.Name = model.Name.Trim();
        model.LogoUrl = string.IsNullOrWhiteSpace(model.LogoUrl) ? null : model.LogoUrl.Trim();

        var response = await _apiClient.PostAsync<AirlineItemViewModel>("/api/v1/airlines", model);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Aviaşirkət yaradılarkən xəta baş verdi.");
            return View(model);
        }

        TempData["Success"] = $"'{model.Name}' ({model.Code}) aviaşirkəti uğurla əlavə edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var response = await _apiClient.GetAsync<AirlineItemViewModel>($"/api/v1/airlines/{id}");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = "Aviaşirkət tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new EditAirlineViewModel
        {
            Id = response.Data.Id,
            Code = response.Data.Code,
            Name = response.Data.Name,
            LogoUrl = response.Data.LogoUrl
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditAirlineViewModel model)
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
            logoUrl = string.IsNullOrWhiteSpace(model.LogoUrl) ? null : model.LogoUrl.Trim()
        };

        var response = await _apiClient.PutAsync<AirlineItemViewModel>($"/api/v1/airlines/{id}", payload);

        if (response == null || !response.Success)
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "Aviaşirkət yenilənərkən xəta baş verdi.");
            return View(model);
        }

        TempData["Success"] = $"'{model.Name}' məlumatları uğurla yeniləndi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _apiClient.DeleteAsync($"/api/v1/airlines/{id}");

        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Aviaşirkət silinərkən xəta baş verdi.";
        }
        else
        {
            TempData["Success"] = "Aviaşirkət uğurla silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
