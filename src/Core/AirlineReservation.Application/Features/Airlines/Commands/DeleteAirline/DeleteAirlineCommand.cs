using AirlineReservation.Application.Common.Models;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.DeleteAirline;

public record DeleteAirlineCommand(int Id) : IRequest<ApiResponse<bool>>;
