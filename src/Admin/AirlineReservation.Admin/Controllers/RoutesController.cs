using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Routes;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class RoutesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<RoutesController> _logger;

    public RoutesController(IApiClient apiClient, ILogger<RoutesController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null)
    {
        var response = await _apiClient.GetAsync<IReadOnlyList<RouteItemViewModel>>("/api/v1/flights/routes");

        this.ShowApiError(response, "Marşrutları yükləmək mümkün olmadı.");
        var routes = response?.Data ?? [];

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            routes = routes.Where(r =>
                r.DepartureAirportIata.ToLowerInvariant().Contains(term) ||
                r.ArrivalAirportIata.ToLowerInvariant().Contains(term) ||
                r.DepartureCity.ToLowerInvariant().Contains(term) ||
                r.ArrivalCity.ToLowerInvariant().Contains(term) ||
                r.DepartureAirportName.ToLowerInvariant().Contains(term) ||
                r.ArrivalAirportName.ToLowerInvariant().Contains(term)
            ).ToList();
        }

        var viewModel = new RoutesIndexViewModel
        {
            Routes = routes,
            Search = search
        };

        return View(viewModel);
    }
}
