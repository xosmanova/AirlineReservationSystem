using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Queries.GetAirportById;

public record GetAirportByIdQuery(int Id) : IRequest<ApiResponse<AirportDto>>;
