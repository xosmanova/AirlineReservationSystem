using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetAllFlights;

public record GetAllFlightsQuery : IRequest<ApiResponse<IReadOnlyList<FlightDto>>>;
