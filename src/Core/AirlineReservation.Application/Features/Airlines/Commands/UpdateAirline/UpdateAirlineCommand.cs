using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airline;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.UpdateAirline;

public record UpdateAirlineCommand(int Id, string Name, string? LogoUrl) : IRequest<ApiResponse<AirlineDto>>;
