using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraft;

public record UpdateAircraftCommand(
    int Id,
    string Model,
    string TailNumber,
    int AirlineId
) : IRequest<ApiResponse<AircraftDto>>;
