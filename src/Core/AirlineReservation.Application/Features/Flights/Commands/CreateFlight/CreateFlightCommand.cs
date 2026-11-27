using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.CreateFlight;

public record CreateFlightCommand(
    string FlightNumber,
    int AirlineId,
    int AircraftId,
    int DepartureAirportId,
    int ArrivalAirportId,
    DateTime DepartureTimeUtc,
    DateTime ArrivalTimeUtc,
    decimal BasePrice,
    int Stops = 0
) : IRequest<ApiResponse<FlightDto>>;
