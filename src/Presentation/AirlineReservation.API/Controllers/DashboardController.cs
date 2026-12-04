using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.Application.Features.Dashboard.Queries.GetDashboardStats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// Operational and strategic administrative KPI metrics and visualization endpoints.
/// </summary>
[Route("api/v1/dashboard")]
[Authorize(Roles = "Admin")]
public class DashboardController : BaseApiController
{
    /// <summary>
    /// Retrieves aggregated KPI metrics, route popularity, daily revenue trends, and flight occupancies.
    /// </summary>
    /// <param name="fromDate">Optional start date for filtering metrics.</param>
    /// <param name="toDate">Optional end date for filtering metrics.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Standardized ApiResponse containing calculated dashboard statistics.</returns>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<DashboardStatsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetStats(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetDashboardStatsQuery(fromDate, toDate), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
