using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.CancelFlight;

public sealed record CancelFlightCommand(int FlightId) : IRequest<ApiResponse<FlightCancellationResultDto>>;
