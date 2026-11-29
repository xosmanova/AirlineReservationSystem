using System.Web;
using AirlineReservation.Admin.Models.Bookings;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class BookingsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<BookingsController> _logger;
    private const int PageSize = 10;

    public BookingsController(IApiClient apiClient, ILogger<BookingsController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1)
    {
        var queryParams = new List<string>
        {
            $"pageNumber={Math.Max(1, page)}",
            $"pageSize={PageSize}"
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            queryParams.Add($"search={HttpUtility.UrlEncode(search.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            queryParams.Add($"status={HttpUtility.UrlEncode(status.Trim())}");
        }

        if (fromDate.HasValue)
        {
            queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        }

        if (toDate.HasValue)
        {
            queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        }

        var url = $"/api/v1/bookings?{string.Join("&", queryParams)}";
        var response = await _apiClient.GetAsync<PagedBookingsViewModel>(url);

        var pagedData = response?.Data ?? new PagedBookingsViewModel
        {
            Items = [],
            TotalCount = 0,
            Page = page,
            PageSize = PageSize
        };

        if (response != null && !response.Success)
        {
            TempData["ErrorMessage"] = response.Message ?? "Rezervasiyaları yükləyərkən xəta baş verdi.";
        }

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            routeParams["status"] = status;
        }

        if (fromDate.HasValue)
        {
            routeParams["fromDate"] = fromDate.Value.ToString("yyyy-MM-dd");
        }

        if (toDate.HasValue)
        {
            routeParams["toDate"] = toDate.Value.ToString("yyyy-MM-dd");
        }

        var viewModel = new BookingsIndexViewModel
        {
            Bookings = pagedData.Items,
            Search = search,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate,
            Pagination = new PaginationModel
            {
                CurrentPage = Math.Max(1, pagedData.Page),
                TotalPages = Math.Max(1, pagedData.TotalPages),
                PageSize = PageSize,
                TotalItems = pagedData.TotalCount,
                Action = nameof(Index),
                Controller = "Bookings",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }
}
