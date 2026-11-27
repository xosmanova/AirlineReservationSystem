using AirlineReservation.Application.Common.Models;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.DeleteAircraft;

public record DeleteAircraftCommand(int Id) : IRequest<ApiResponse<bool>>;
