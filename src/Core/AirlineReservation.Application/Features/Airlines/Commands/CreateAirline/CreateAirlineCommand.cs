using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airline;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.CreateAirline;

public record CreateAirlineCommand(string Code, string Name, string? LogoUrl) : IRequest<ApiResponse<AirlineDto>>;
