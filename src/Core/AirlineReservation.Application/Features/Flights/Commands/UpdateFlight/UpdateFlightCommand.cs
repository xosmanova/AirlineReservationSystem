using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;

/// <summary>
/// Updates a flight's schedule, aircraft and base price. Never changes the status.
/// </summary>
public record UpdateFlightCommand(
    int Id,
    int AircraftId,
    DateTime DepartureTimeUtc,
    DateTime ArrivalTimeUtc,
    decimal BasePrice
) : IRequest<ApiResponse<FlightDto>>;
