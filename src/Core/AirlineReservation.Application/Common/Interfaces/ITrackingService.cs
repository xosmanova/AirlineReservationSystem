using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Interfaces;

/// <summary>
/// Service calculating real-time flight position, great-circle trajectories, bearing, and altitude telemetry.
/// </summary>
public interface ITrackingService
{
    FlightTrackingDto CalculateTelemetry(Flight flight, DateTime nowUtc);
}
