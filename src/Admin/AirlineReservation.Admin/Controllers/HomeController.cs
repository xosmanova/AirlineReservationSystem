using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AirlineReservation.Admin.Models;
using AirlineReservation.Admin.Models.Dashboard;
using AirlineReservation.Admin.Services;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class HomeController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IApiClient apiClient, ILogger<HomeController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
    {
        var queryParams = new List<string>();
        if (fromDate.HasValue)
            queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        if (toDate.HasValue)
            queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");

        var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
        var endpoint = $"/api/v1/dashboard/stats{queryString}";

        var response = await _apiClient.GetAsync<DashboardViewModel>(endpoint);

        var model = response?.Data ?? new DashboardViewModel();
        model.FromDate = fromDate;
        model.ToDate = toDate;

        if (response != null && !response.Success)
        {
            TempData["ErrorMessage"] = response.Message ?? "Statistika məlumatlarını yükləmək mümkün olmadı.";
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
