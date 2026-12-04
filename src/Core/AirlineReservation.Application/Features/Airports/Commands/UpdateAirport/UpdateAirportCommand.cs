using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Commands.UpdateAirport;

public record UpdateAirportCommand(
    int Id,
    string Name,
    string City,
    string Country,
    string TimeZone,
    string? Aliases
) : IRequest<ApiResponse<AirportDto>>;
