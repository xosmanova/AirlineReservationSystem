using AirlineReservation.Application.Common.Models;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Commands.DeleteAirport;

public record DeleteAirportCommand(int Id) : IRequest<ApiResponse<bool>>;
