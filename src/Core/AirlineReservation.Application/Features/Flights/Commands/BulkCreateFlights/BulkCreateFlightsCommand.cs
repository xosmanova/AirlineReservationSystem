using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.BulkCreateFlights;

public sealed record BulkCreateFlightsCommand(
    string FlightNumber,
    int AirlineId,
    int AircraftId,
    int DepartureAirportId,
    int ArrivalAirportId,
    TimeSpan DepartureTimeOfDay,
    int DurationMinutes,
    DateOnly StartDate,
    DateOnly EndDate,
    IReadOnlyList<DayOfWeek> DaysOfWeek,
    decimal BasePrice,
    int Stops = 0
) : IRequest<ApiResponse<BulkCreateFlightsResultDto>>;
