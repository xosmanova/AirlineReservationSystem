using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftById;

public record GetAircraftByIdQuery(int Id) : IRequest<ApiResponse<AircraftDto>>;
