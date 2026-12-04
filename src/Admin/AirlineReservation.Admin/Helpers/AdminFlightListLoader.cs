using System.Web;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Services;

namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Loads one page of GET /api/v1/flights/admin. Filtering, sorting (upcoming soonest first, then past)
/// and paging happen in the API; the admin no longer downloads every flight.
/// </summary>
public static class AdminFlightListLoader
{
    public static async Task<(PagedFlightsViewModel Page, ApiResponse<PagedFlightsViewModel>? Response)> LoadAsync(
        IApiClient apiClient,
        int page,
        int pageSize,
        string? search = null,
        string? origin = null,
        string? destination = null,
        FlightStatus? status = null)
    {
        var requestedPage = Math.Max(1, page);
        var response = await apiClient.GetAsync<PagedFlightsViewModel>(
            BuildUrl(requestedPage, pageSize, search, origin, destination, status));

        // A page number past the end (old link, filter changed) shows the last page, as before
        if (response is { Success: true, Data: { Items.Count: 0, TotalCount: > 0 } data } && requestedPage > data.TotalPages)
        {
            response = await apiClient.GetAsync<PagedFlightsViewModel>(
                BuildUrl(data.TotalPages, pageSize, search, origin, destination, status));
        }

        var result = response is { Success: true, Data: not null }
            ? response.Data
            : new PagedFlightsViewModel { Items = [], TotalCount = 0, Page = 1, PageSize = pageSize };

        return (result, response);
    }

    public static string BuildUrl(
        int page,
        int pageSize,
        string? search,
        string? origin,
        string? destination,
        FlightStatus? status)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };

        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={HttpUtility.UrlEncode(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(origin)) query.Add($"origin={HttpUtility.UrlEncode(origin.Trim())}");
        if (!string.IsNullOrWhiteSpace(destination)) query.Add($"destination={HttpUtility.UrlEncode(destination.Trim())}");
        if (status.HasValue) query.Add($"status={status.Value}");

        return $"/api/v1/flights/admin?{string.Join("&", query)}";
    }
}
