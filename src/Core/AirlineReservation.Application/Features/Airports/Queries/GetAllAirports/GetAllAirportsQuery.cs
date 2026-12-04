using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Queries.GetAllAirports;

public record GetAllAirportsQuery : IRequest<ApiResponse<IReadOnlyList<AirportDto>>>;
