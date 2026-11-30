using AirlineReservation.Admin.Models.Reviews;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class ReviewsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<ReviewsController> _logger;

    public ReviewsController(IApiClient apiClient, ILogger<ReviewsController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status)
    {
        var endpoint = "/api/v1/reviews";
        if (!string.IsNullOrWhiteSpace(status))
        {
            endpoint += $"?status={status}";
        }

        var response = await _apiClient.GetAsync<List<ReviewAdminViewModel>>(endpoint);
        var reviews = response?.Data ?? [];

        // Count all statuses for tabs
        var allResponse = await _apiClient.GetAsync<List<ReviewAdminViewModel>>("/api/v1/reviews");
        var allList = allResponse?.Data ?? [];

        var viewModel = new ReviewListViewModel
        {
            Reviews = reviews,
            SelectedStatus = status,
            PendingCount = allList.Count(r => r.Status == "Pending"),
            ApprovedCount = allList.Count(r => r.Status == "Approved"),
            RejectedCount = allList.Count(r => r.Status == "Rejected")
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Moderate(int id, string actionType, string? notes, string? returnStatus)
    {
        bool isApprove = string.Equals(actionType, "Approve", StringComparison.OrdinalIgnoreCase);
        var payload = new
        {
            status = isApprove ? 1 : 2, // 1 = Approved, 2 = Rejected
            moderatorNotes = notes
        };

        var response = await _apiClient.PutAsync<ReviewAdminViewModel>($"/api/v1/reviews/{id}/moderate", payload);

        if (response != null && response.Success)
        {
            TempData["SuccessMessage"] = isApprove
                ? $"Rəy #{id} təsdiqləndi və saytda dərc olundu."
                : $"Rəy #{id} rədd edildi.";
        }
        else
        {
            TempData["ErrorMessage"] = response?.Message ?? "Moderasiya zamanı xəta baş verdi.";
        }

        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }
}
