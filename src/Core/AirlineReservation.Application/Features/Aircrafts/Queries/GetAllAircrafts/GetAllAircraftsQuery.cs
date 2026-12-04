using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Queries.GetAllAircrafts;

public record GetAllAircraftsQuery : IRequest<ApiResponse<IReadOnlyList<AircraftDto>>>;
