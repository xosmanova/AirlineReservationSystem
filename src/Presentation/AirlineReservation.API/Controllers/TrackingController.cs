using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Application.Features.Tracking.Queries.GetFlightTracking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// Live flight tracking endpoints calculating great circle arc trajectories, intermediate position, and telemetry.
/// </summary>
[Route("api/v1/tracking")]
public class TrackingController : BaseApiController
{
    /// <summary>
    /// Retrieves live tracking telemetry, great circle coordinates, current position, bearing, and altitude for a specific flight.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Standardized ApiResponse containing telemetry and polyline coordinates.</returns>
    [HttpGet("flights/{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<FlightTrackingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFlightTracking(int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetFlightTrackingQuery(id), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
