using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.CreateAircraft;

public record CreateAircraftCommand(
    string Model,
    string TailNumber,
    int AirlineId,
    int TotalRows,
    string LayoutType
) : IRequest<ApiResponse<AircraftDto>>;
