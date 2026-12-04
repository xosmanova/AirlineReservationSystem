using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;

public record UpdateFlightStatusCommand(int Id, FlightStatus Status) : IRequest<ApiResponse<FlightDto>>;
