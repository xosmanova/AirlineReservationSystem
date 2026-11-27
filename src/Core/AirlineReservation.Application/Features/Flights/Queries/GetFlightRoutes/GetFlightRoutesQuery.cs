using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetFlightRoutes;

public sealed record GetFlightRoutesQuery : IRequest<ApiResponse<IReadOnlyList<FlightRouteSummaryDto>>>;
