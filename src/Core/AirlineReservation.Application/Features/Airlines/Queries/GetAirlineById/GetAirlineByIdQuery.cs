using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airline;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Queries.GetAirlineById;

public record GetAirlineByIdQuery(int Id) : IRequest<ApiResponse<AirlineDto>>;
