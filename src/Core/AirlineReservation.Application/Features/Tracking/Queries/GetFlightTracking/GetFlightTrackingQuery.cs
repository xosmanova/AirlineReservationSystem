using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Tracking;
using MediatR;

namespace AirlineReservation.Application.Features.Tracking.Queries.GetFlightTracking;

/// <summary>
/// Query retrieving real-time flight position, great circle arc trajectory, and altitude telemetry.
/// </summary>
public record GetFlightTrackingQuery(int FlightId) : IRequest<ApiResponse<FlightTrackingDto>>;
