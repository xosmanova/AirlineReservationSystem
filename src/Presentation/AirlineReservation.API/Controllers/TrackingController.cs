using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Application.Features.Tracking.Queries.GetFlightTracking;
using AirlineReservation.Application.Features.Tracking.Queries.GetTrackableFlights;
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
    /// Flights that can be tracked now, for the public flight selector: airborne, departing within
    /// 3 hours or landed within the last 30 minutes (cancelled excluded), at most 100.
    /// Only id, flight number, airport codes and times are returned.
    /// </summary>
    /// <param name="includeFlightId">A flight opened by link (?flightId=) that stays in the list outside the window.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("flights")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TrackableFlightDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTrackableFlights([FromQuery] int? includeFlightId, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetTrackableFlightsQuery(includeFlightId), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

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
