using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;

public record UpdateFlightCommand(
    int Id,
    int AircraftId,
    DateTime DepartureTimeUtc,
    DateTime ArrivalTimeUtc,
    decimal BasePrice,
    FlightStatus Status
) : IRequest<ApiResponse<FlightDto>>;
